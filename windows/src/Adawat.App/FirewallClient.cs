using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Adawat.Core.Firewall;

namespace Adawat.App;

/// <summary>
/// The unelevated side of the firewall helper. One elevated copy of Adawat is started at most
/// once per session; it stays alive on a private named pipe, so the UI never asks for UAC again
/// when the user blocks, unblocks, pauses or blocks all connections. Requests are serialized and
/// every answer is a single JSON line.
/// </summary>
internal static class FirewallClient
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(45);
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(120);
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private static NamedPipeClientStream? _pipe;
    private static StreamReader? _reader;
    private static StreamWriter? _writer;
    private static string? _pipeName;
    private static volatile bool _connected;
    private static volatile bool _warmingUp;
    private static volatile string _lastError = "";
    private static volatile string _lastConnectError = "";

    /// <summary>True when firewall changes can run now, either directly or through the helper.</summary>
    public static bool Connected => FirewallManager.IsElevated() || IsPipeAlive();

    /// <summary>True while the app is waiting for the Grant access UAC prompt.</summary>
    public static bool WarmingUp => _warmingUp;

    public static string LastError => _lastError;

    /// <summary>
    /// Connects to an existing helper or starts the elevated helper. Called by the "Grant access"
    /// button and keeps the helper alive for the rest of the session.
    /// </summary>
    public static async Task<bool> WarmUpAsync(bool interactive)
    {
        if (FirewallManager.IsElevated()) return true;
        Log.Write($"firewall: warm-up requested (interactive={interactive})");
        await Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var ok = await EnsureConnectedAsync(interactive).ConfigureAwait(false);
            Log.Write(ok
                ? "firewall: helper ready"
                : $"firewall: helper not ready: {_lastError}");
            FirewallStatusCache.Refresh();
            return ok;
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>Sends one firewall request; never starts UAC by itself.</summary>
    public static async Task<FirewallResponse> ApplyAsync(FirewallRequest request)
    {
        if (FirewallManager.IsElevated())
        {
            var direct = await Task.Run(() => FirewallManager.Execute(request)).ConfigureAwait(false);
            FirewallStatusCache.Refresh();
            return direct;
        }

        await Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!await EnsureConnectedAsync(interactive: false).ConfigureAwait(false))
                return Failure(
                    string.IsNullOrWhiteSpace(_lastError)
                        ? "Administrator access is not available. Press Grant access to approve it once."
                        : _lastError,
                    needsElevation: true);

            try
            {
                await _writer!.WriteLineAsync(JsonSerializer.Serialize(request, FirewallManager.LineJson)).ConfigureAwait(false);
                await _writer.FlushAsync().ConfigureAwait(false);

                using var timeout = new CancellationTokenSource(RequestTimeout);
                var line = await _reader!.ReadLineAsync(timeout.Token).ConfigureAwait(false);
                if (line is null)
                {
                    Disconnect();
                    return Failure("The firewall helper closed the connection. Press Grant access to reconnect.", needsElevation: true);
                }
                return JsonSerializer.Deserialize<FirewallResponse>(line, FirewallManager.LineJson)
                       ?? Failure("The firewall helper returned an empty answer.");
            }
            catch (OperationCanceledException)
            {
                Disconnect();
                return Failure("The firewall helper did not answer in time. Press Grant access to reconnect.", needsElevation: true);
            }
            catch (Exception e)
            {
                Disconnect();
                return Failure($"The firewall helper failed: {e.Message}", needsElevation: true);
            }
        }
        finally
        {
            Gate.Release();
            FirewallStatusCache.Refresh();
        }
    }

    /// <summary>
    /// Sends one network-measurement request to the elevated helper. Polling uses a short timeout
    /// so a stopped helper cannot freeze the UI or hold the pipe gate for the firewall timeout.
    /// </summary>
    public static async Task<FirewallResponse> SendNetworkAsync(FirewallRequest request, CancellationToken token, int timeoutSeconds = 5)
    {
        await Gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (!await EnsureConnectedAsync(interactive: false).ConfigureAwait(false))
                return Failure(
                    string.IsNullOrWhiteSpace(_lastError)
                        ? "Administrator access is not available. Press Grant access to approve it once."
                        : _lastError,
                    needsElevation: true);

            try
            {
                await _writer!.WriteLineAsync(JsonSerializer.Serialize(request, FirewallManager.LineJson)).ConfigureAwait(false);
                await _writer.FlushAsync().ConfigureAwait(false);

                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
                var line = await _reader!.ReadLineAsync(timeout.Token).ConfigureAwait(false);
                if (line is null)
                {
                    Disconnect();
                    return Failure("The firewall helper closed the connection. Press Grant access to reconnect.", needsElevation: true);
                }
                return JsonSerializer.Deserialize<FirewallResponse>(line, FirewallManager.LineJson)
                       ?? Failure("The firewall helper returned an empty answer.");
            }
            catch (OperationCanceledException)
            {
                Disconnect();
                return Failure("The firewall helper did not answer in time. Press Grant access to reconnect.", needsElevation: true);
            }
            catch (Exception e)
            {
                Disconnect();
                return Failure($"The firewall helper failed: {e.Message}", needsElevation: true);
            }
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>Stops the elevated helper when Adawat exits.</summary>
    public static void Shutdown()
    {
        var acquired = false;
        try
        {
            acquired = Gate.Wait(TimeSpan.FromSeconds(2));
            if (_connected && _writer is not null)
            {
                _writer.WriteLine("{\"Action\":\"shutdown\"}");
                _writer.Flush();
                try { _pipe?.WaitForPipeDrain(); } catch (Exception) { }
            }
        }
        catch (Exception) { }
        finally
        {
            Disconnect();
            if (acquired) Gate.Release();
        }
    }

    private static async Task<bool> EnsureConnectedAsync(bool interactive)
    {
        if (IsPipeAlive()) return true;
        Disconnect();
        if (_pipeName is not null && await TryConnectAsync(_pipeName).ConfigureAwait(false)) return true;
        Disconnect();

        if (!interactive)
        {
            if (string.IsNullOrWhiteSpace(_lastError))
                _lastError = "Administrator access has not been granted. Press Grant access to approve it once.";
            return false;
        }

        _warmingUp = true;
        try
        {
            _lastError = "";
            _lastConnectError = "";
            Process? helper = null;
            var pipeName = NewPipeName();
            _pipeName = pipeName;
            try
            {
                var (file, arguments) = HelperCommand(pipeName);
                Log.Write($"firewall: starting elevated helper '{file} {arguments}'");
                helper = Process.Start(new ProcessStartInfo
                {
                    FileName = file,
                    Arguments = arguments,
                    Verb = "runas",
                    UseShellExecute = true,
                    WorkingDirectory = AppContext.BaseDirectory,
                });
                Log.Write($"firewall: elevated helper process started pid={helper?.Id}");
            }
            catch (Win32Exception e) when (e.NativeErrorCode == 1223)
            {
                _pipeName = null;
                _lastError = "Administrator approval was cancelled.";
                Log.Write("firewall: elevated helper start cancelled");
                return false;
            }
            catch (Exception e)
            {
                _pipeName = null;
                _lastError = $"Could not start the elevated firewall helper: {e.Message}";
                Log.Write($"firewall: elevated helper start failed: {e}");
                return false;
            }

            try
            {
                var deadline = DateTime.UtcNow + StartTimeout;
                while (DateTime.UtcNow < deadline)
                {
                    if (await TryConnectAsync(pipeName).ConfigureAwait(false))
                    {
                        Log.Write("firewall: connected to elevated helper pipe");
                        return true;
                    }
                    if (helper is { HasExited: true })
                    {
                        _pipeName = null;
                        var detail = string.IsNullOrWhiteSpace(_lastConnectError) ? "" : $" Last error: {_lastConnectError}";
                        _lastError = $"The elevated firewall helper exited before connecting (code {helper.ExitCode}).{detail}";
                        Log.Write($"firewall: elevated helper exited before connecting (code {helper.ExitCode}){detail}");
                        return false;
                    }
                    await Task.Delay(250).ConfigureAwait(false);
                }
                _pipeName = null;
                var timeoutDetail = string.IsNullOrWhiteSpace(_lastConnectError) ? "" : $" Last error: {_lastConnectError}";
                _lastError = $"The elevated firewall helper did not connect in time.{timeoutDetail}";
                Log.Write($"firewall: elevated helper connection timed out{timeoutDetail}");
                return false;
            }
            finally
            {
                helper?.Dispose();
            }
        }
        finally
        {
            _warmingUp = false;
        }
    }

    private static string NewPipeName() =>
        "Adawat.Firewall.v1." + UserSuffix() + "." + Guid.NewGuid().ToString("N");

    private static bool IsPipeAlive()
    {
        try
        {
            return _connected && _pipe is { IsConnected: true };
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static async Task<bool> TryConnectAsync(string pipeName)
    {
        NamedPipeClientStream? pipe = null;
        try
        {
            pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(250).ConfigureAwait(false);
            var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 4096, leaveOpen: true);
            var writer = new StreamWriter(pipe, new UTF8Encoding(false), 4096, leaveOpen: true)
            {
                AutoFlush = true,
                NewLine = "\n",
            };
            _pipe = pipe;
            _reader = reader;
            _writer = writer;
            _connected = true;
            _lastError = "";
            _lastConnectError = "";
            return true;
        }
        catch (Exception e)
        {
            _lastConnectError = e.Message;
            try { pipe?.Dispose(); } catch { }
            return false;
        }
    }

    private static void Disconnect()
    {
        _connected = false;
        try { _reader?.Dispose(); } catch { }
        try { _writer?.Dispose(); } catch { }
        try { _pipe?.Dispose(); } catch { }
        _reader = null;
        _writer = null;
        _pipe = null;
    }

    private static (string File, string Arguments) HelperCommand(string pipeName)
    {
        var process = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(process) || !File.Exists(process))
            process = Path.Combine(AppContext.BaseDirectory, "Adawat.exe");

        var helperArgs = $"{FirewallManager.HelperServerArgument} {Quote(pipeName)}";
        if (string.Equals(Path.GetFileName(process), "dotnet.exe", StringComparison.OrdinalIgnoreCase))
        {
            var assembly = Path.Combine(AppContext.BaseDirectory, "Adawat.dll");
            return (process, $"{Quote(assembly)} {helperArgs}");
        }
        return (process, helperArgs);
    }

    private static string UserSuffix()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var sid = identity.User?.Value ?? "user";
            return sid.Replace('-', '_');
        }
        catch (Exception)
        {
            return "user";
        }
    }

    private static string Quote(string value) =>
        value.Length > 0 && value.IndexOfAny([' ', '\t', '&', '(', ')', '^']) < 0 && !value.Contains('"')
            ? value
            : "\"" + value.Replace("\"", "\\\"") + "\"";

    private static FirewallResponse Failure(string message, bool needsElevation = false) =>
        new() { Success = false, Message = message, NeedsElevation = needsElevation };
}
