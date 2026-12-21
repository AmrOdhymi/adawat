using Adawat.Core.Firewall;

namespace Adawat.App;

/// <summary>A cached, off-UI-thread view of Adawat's firewall rules and helper readiness.</summary>
internal sealed record FirewallBadge(
    bool Known,
    bool Readable,
    bool HelperReady,
    bool BlockingActive,
    bool BlockingEnabled,
    bool AllBlocked,
    int BlockedCount)
{
    public static FirewallBadge Initial => new(false, false, false, false, false, false, 0);
}

/// <summary>
/// Reads the Windows Firewall state every few seconds on a worker thread so the taskbar blocker
/// status icon never blocks the UI thread on COM. Actions that change rules refresh it immediately.
/// </summary>
internal static class FirewallStatusCache
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);
    private static readonly object Gate = new();
    private static Timer? _timer;
    private static int _refreshing;
    private static int _pending;
    private static volatile FirewallBadge _current = FirewallBadge.Initial;

    public static FirewallBadge Current => _current;

    public static event Action? Changed;

    public static void Start()
    {
        lock (Gate)
        {
            if (_timer is not null) return;
            _timer = new Timer(_ => Refresh(), null, TimeSpan.Zero, Interval);
        }
    }

    public static void Stop()
    {
        Timer? timer;
        lock (Gate)
        {
            timer = _timer;
            _timer = null;
        }
        timer?.Dispose();
    }

    /// <summary>Queues an off-thread refresh after a firewall or helper state change.</summary>
    public static void Refresh()
    {
        Interlocked.Exchange(ref _pending, 1);
        ThreadPool.QueueUserWorkItem(_ => Drain());
    }

    private static void Drain()
    {
        if (Interlocked.CompareExchange(ref _refreshing, 1, 0) != 0) return;
        try
        {
            while (Interlocked.Exchange(ref _pending, 0) == 1)
                ReadAndPublish();
        }
        finally
        {
            Volatile.Write(ref _refreshing, 0);
        }
        // A refresh requested between the final loop check and releasing the flag is not lost.
        if (Volatile.Read(ref _pending) == 1)
            ThreadPool.QueueUserWorkItem(_ => Drain());
    }

    private static void ReadAndPublish()
    {
        try
        {
            var helperReady = FirewallClient.Connected;
            var state = FirewallManager.ReadState();
            var active = state.Readable && (state.BlockingEnabled || state.AllBlocked);
            var next = new FirewallBadge(
                true,
                state.Readable,
                helperReady,
                active,
                state.BlockingEnabled,
                state.AllBlocked,
                state.BlockedPaths.Count);
            if (next == _current) return;
            Publish(next);
        }
        catch (Exception e)
        {
            Log.Write($"firewall status refresh failed: {e.Message}");
            try
            {
                var unavailable = new FirewallBadge(true, false, FirewallClient.Connected, false, false, false, 0);
                if (unavailable != _current) Publish(unavailable);
            }
            catch (Exception) { }
        }
    }

    private static void Publish(FirewallBadge next)
    {
        _current = next;
        if (Changed is not { } changed) return;
        foreach (var handler in changed.GetInvocationList())
        {
            try { ((Action)handler)(); }
            catch (Exception e) { Log.Write($"firewall status listener failed: {e.Message}"); }
        }
    }
}
