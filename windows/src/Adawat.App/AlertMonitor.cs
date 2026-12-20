using System.Windows.Threading;
using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// Watches the sensor readings against the user's limits and raises Adawat's own top-screen alerts.
/// A limit must be crossed for two seconds in a row, alerts repeat at most once every five minutes,
/// and a sensor re-arms only after it recovers by a small hysteresis margin. Missing readings
/// (temperatures without the helper, FPS with no foreground frames) are ignored.
/// </summary>
public static class AlertMonitor
{
    private static readonly TimeSpan Sustain = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(5);
    private const double Gigabyte = 1024.0 * 1024.0 * 1024.0;

    private static readonly Dictionary<string, State> States = new();
    private static DispatcherTimer? _timer;
    private static long _lastTempSweep;

    private sealed class State
    {
        public DateTime OverSince;
        public bool Alerted;
        public DateTime LastFired;
    }

    public static void Start()
    {
        if (_timer is not null) return;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _lastTempSweep = Environment.TickCount64 - 3_600_000;
        _timer.Tick += (_, _) =>
        {
            var now = Environment.TickCount64;
            if (now - _lastTempSweep >= 3_600_000)
            {
                _lastTempSweep = now;
                _ = Task.Run(Output.MaybeCleanStaleTemp);
            }
            Evaluate();
        };
        _timer.Start();
    }

    public static void Stop()
    {
        _timer?.Stop();
        _timer = null;
        States.Clear();
    }

    private static void Evaluate()
    {
        var settings = Settings.Current;
        if (!settings.AlertsEnabled)
        {
            foreach (var state in States.Values)
            {
                state.OverSince = default;
                state.Alerted = false;
            }
            return;
        }

        var sample = SystemMonitor.Current;
        var now = DateTime.UtcNow;
        var storage = StorageMonitor.Selected();
        var storageName = storage is null
            ? "Storage"
            : string.Equals(storage.Id, StorageMonitor.AllVolumesId, StringComparison.OrdinalIgnoreCase)
                ? "Storage (all drives)"
                : storage.Parts.Count > 0
                    ? $"Storage {StorageMonitor.DisplayName(storage)} ({string.Join(", ", storage.Parts)})"
                    : $"Storage {storage.Id}";
        double? storageUsed = storage is { Total: > 0 } ? storage.UsedPercent : null;
        double? storageFree = storage is { Total: > 0 } ? storage.Free / Gigabyte : null;
        double? ramFree = sample.RamTotal > 0 ? (sample.RamTotal - sample.RamUsed) / Gigabyte : null;
        double? fps = sample.Fps is { } frameRate && frameRate > 0 ? frameRate : null;
        var ramUsedGb = sample.RamUsed / Gigabyte;
        var ramTotalGb = sample.RamTotal / Gigabyte;

        Check("cpu-temp", settings.AlertCpuTemp, sample.CpuTemperature, settings.AlertCpuTempLimit,
            high: true, hysteresis: 3, now, "CPU temperature",
            (value, limit) => $"CPU is at {value:0} °C (limit {limit:0} °C).");
        Check("gpu-temp", settings.AlertGpuTemp, sample.GpuTemperature, settings.AlertGpuTempLimit,
            high: true, hysteresis: 3, now, "GPU temperature",
            (value, limit) => $"GPU is at {value:0} °C (limit {limit:0} °C).");
        Check("cpu-load", settings.AlertCpuLoad, sample.CpuPercent, settings.AlertCpuLoadLimit,
            high: true, hysteresis: 5, now, "CPU load",
            (value, limit) => $"CPU load is {value:0}% (limit {limit:0}%).");
        Check("gpu-load", settings.AlertGpuLoad, sample.GpuPercent, settings.AlertGpuLoadLimit,
            high: true, hysteresis: 5, now, "GPU load",
            (value, limit) => $"GPU load is {value:0}% (limit {limit:0}%).");
        Check("ram-used", settings.AlertRamUsed, sample.RamTotal > 0 ? sample.RamPercent : null, settings.AlertRamUsedLimit,
            high: true, hysteresis: 3, now, "Memory usage",
            (value, limit) => $"Memory is {value:0}% used — {ramUsedGb:0.0} of {ramTotalGb:0.0} GB (limit {limit:0}%).");
        Check("ram-free", settings.AlertRamFree, ramFree, settings.AlertRamFreeLimit,
            high: false, hysteresis: 0.25, now, "Memory free",
            (value, limit) => $"Only {value:0.0} GB of memory is free (limit {limit:0.0} GB).");
        Check("storage-used", settings.AlertStorageUsed, storageUsed, settings.AlertStorageUsedLimit,
            high: true, hysteresis: 3, now, "Storage space",
            (value, limit) => $"{storageName} is {value:0}% full (limit {limit:0}%).");
        Check("storage-free", settings.AlertStorageFree, storageFree, settings.AlertStorageFreeLimit,
            high: false, hysteresis: 0.5, now, $"{storageName} free space",
            (value, limit) => $"{storageName} has {value:0.0} GB free (limit {limit:0.0} GB).");
        Check("low-fps", settings.AlertLowFps, fps, settings.AlertLowFpsLimit,
            high: false, hysteresis: 5, now, "Low frame rate",
            (value, limit) => $"Frame rate dropped to {value:0} FPS (limit {limit:0} FPS).");
    }

    private static void Check(
        string key,
        bool enabled,
        double? value,
        double limit,
        bool high,
        double hysteresis,
        DateTime now,
        string title,
        Func<double, double, string> describe)
    {
        if (!States.TryGetValue(key, out var state))
        {
            state = new State();
            States[key] = state;
        }
        if (!enabled)
        {
            state.OverSince = default;
            state.Alerted = false;
            return;
        }
        if (value is not { } reading || !double.IsFinite(reading))
        {
            state.OverSince = default;
            return;
        }

        var over = high ? reading >= limit : reading <= limit;
        var cleared = high ? reading <= limit - hysteresis : reading >= limit + hysteresis;
        if (state.Alerted)
        {
            if (cleared)
            {
                state.Alerted = false;
                state.OverSince = default;
            }
            return;
        }
        if (!over)
        {
            state.OverSince = default;
            return;
        }
        if (state.OverSince == default) state.OverSince = now;
        if (now - state.OverSince < Sustain) return;
        if (state.LastFired != default && now - state.LastFired < Cooldown) return;

        state.Alerted = true;
        state.LastFired = now;
        AlertNotifier.Show(title, describe(reading, limit));
    }
}
