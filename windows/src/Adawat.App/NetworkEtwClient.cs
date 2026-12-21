using Adawat.Core;
using Adawat.Core.Firewall;

namespace Adawat.App;

/// <summary>
/// Opt-in advanced traffic mode. The already elevated firewall helper owns a
/// Microsoft-Windows-Kernel-Network ETW session and answers cumulative per-program counters on
/// the same JSON-line named pipe. When Adawat itself is elevated the session runs in-process.
/// Turning advanced mode off or losing the helper drops back to unelevated TCP statistics.
/// </summary>
internal static class NetworkEtwClient
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
    private static readonly SemaphoreSlim Lifecycle = new(1, 1);

    private static CancellationTokenSource? _loop;
    private static Task? _pump;
    private static NetworkEtwSession? _local;
    private static volatile bool _enabled;
    private static volatile bool _busy;
    private static volatile string _lastError = "";

    public static bool Enabled => _enabled;

    public static bool Busy => _busy;

    public static string LastError => _lastError;

    public static async Task<bool> EnableAsync()
    {
        await Lifecycle.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_enabled) return true;
            _busy = true;
            _lastError = "";
            try
            {
                if (FirewallManager.IsElevated())
                {
                    var session = new NetworkEtwSession();
                    if (!session.Start(out var error))
                    {
                        session.Dispose();
                        _lastError = string.IsNullOrWhiteSpace(error) ? "Could not start advanced mode." : error;
                        Log.Write($"advanced mode: local start failed: {_lastError}");
                        NetworkProcessMonitor.ResetAdvanced();
                        return false;
                    }
                    _local = session;
                    _enabled = true;
                    StartPump(local: true);
                }
                else
                {
                    if (!FirewallClient.Connected)
                    {
                        _lastError = "Administrator access is needed first. Press Grant access to approve it once.";
                        return false;
                    }
                    var response = await FirewallClient.SendNetworkAsync(
                        new FirewallRequest { Action = "network-advanced-start" }, CancellationToken.None, 20).ConfigureAwait(false);
                    if (!response.Success || !response.NetworkAdvanced)
                    {
                        _lastError = string.IsNullOrWhiteSpace(response.Message)
                            ? "Could not start advanced mode."
                            : response.Message;
                        Log.Write($"advanced mode: helper start failed: {_lastError}");
                        NetworkProcessMonitor.ResetAdvanced();
                        return false;
                    }
                    _enabled = true;
                    StartPump(local: false);
                }
                Log.Write($"advanced mode: enabled (local={FirewallManager.IsElevated()})");
                return true;
            }
            catch (Exception e)
            {
                _enabled = false;
                _lastError = $"Could not start advanced mode: {e.Message}";
                Log.Write($"advanced mode: start exception: {e}");
                StopLocalLocked();
                NetworkProcessMonitor.ResetAdvanced();
                return false;
            }
            finally
            {
                _busy = false;
            }
        }
        finally
        {
            Lifecycle.Release();
        }
    }

    public static async Task DisableAsync()
    {
        await Lifecycle.WaitAsync().ConfigureAwait(false);
        try
        {
            var wasEnabled = _enabled || _loop != null || _local != null;
            _enabled = false;
            var cts = _loop;
            var pump = _pump;
            _loop = null;
            _pump = null;
            cts?.Cancel();
            if (pump != null)
            {
                try { await pump.WaitAsync(TimeSpan.FromSeconds(6)).ConfigureAwait(false); }
                catch (Exception) { }
            }
            cts?.Dispose();
            NetworkProcessMonitor.ResetAdvanced();

            if (_local != null)
            {
                StopLocalLocked();
                await Task.CompletedTask.ConfigureAwait(false);
            }
            else if (wasEnabled && !FirewallManager.IsElevated() && FirewallClient.Connected)
            {
                try
                {
                    await FirewallClient.SendNetworkAsync(
                        new FirewallRequest { Action = "network-advanced-stop" }, CancellationToken.None, 5).ConfigureAwait(false);
                }
                catch (Exception e)
                {
                    Log.Write($"advanced mode: stop request failed: {e.Message}");
                }
            }
            if (wasEnabled) Log.Write("advanced mode: disabled");
        }
        finally
        {
            Lifecycle.Release();
        }
    }

    private static void StartPump(bool local)
    {
        var cts = new CancellationTokenSource();
        _loop = cts;
        _pump = Task.Run(() => PumpAsync(local, cts.Token));
    }

    private static async Task PumpAsync(bool local, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                IReadOnlyList<NetworkEtwCounter> counters;
                if (local)
                {
                    var session = _local;
                    if (session is null) break;
                    counters = session.Snapshot();
                    if (!session.IsRunning)
                    {
                        _lastError = "Advanced mode stopped unexpectedly; using TCP-only measurement.";
                        Log.Write("advanced mode: local ETW session stopped unexpectedly");
                        _enabled = false;
                        NetworkProcessMonitor.ResetAdvanced();
                        return;
                    }
                }
                else
                {
                    var response = await FirewallClient.SendNetworkAsync(
                        new FirewallRequest { Action = "network-rates" }, token, 5).ConfigureAwait(false);
                    if (token.IsCancellationRequested) break;
                    if (!response.Success || !response.NetworkAdvanced)
                    {
                        _lastError = string.IsNullOrWhiteSpace(response.Message)
                            ? "Advanced mode stopped; using TCP-only measurement."
                            : response.Message;
                        Log.Write($"advanced mode: helper poll failed: {_lastError}");
                        _enabled = false;
                        NetworkProcessMonitor.ResetAdvanced();
                        FirewallStatusCache.Refresh();
                        return;
                    }
                    counters = response.NetworkCounters ?? [];
                }

                if (token.IsCancellationRequested) break;
                NetworkProcessMonitor.IngestAdvanced(counters);
                await Task.Delay(PollInterval, token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            if (!token.IsCancellationRequested)
            {
                _lastError = $"Advanced mode stopped: {e.Message}";
                Log.Write($"advanced mode: pump failed: {e}");
                _enabled = false;
                NetworkProcessMonitor.ResetAdvanced();
            }
        }
    }

    /// <summary>Stops the poll loop and any in-process ETW session when Adawat exits.</summary>
    public static void Shutdown()
    {
        try
        {
            _enabled = false;
            _loop?.Cancel();
            _loop?.Dispose();
            _loop = null;
            _pump = null;
            StopLocalLocked();
            NetworkProcessMonitor.ResetAdvanced();
        }
        catch (Exception)
        {
        }
    }

    private static void StopLocalLocked()
    {
        var local = _local;
        _local = null;
        if (local is null) return;
        try { local.Stop(); } catch (Exception) { }
        try { local.Dispose(); } catch (Exception) { }
    }
}
