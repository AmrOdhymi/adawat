using System.IO;
using System.Windows;
using System.Windows.Threading;
using Adawat.Core;
using Adawat.Core.Backup;

namespace Adawat.App;

/// <summary>
/// Runs the optional periodic backup while Adawat is open. It waits a little after startup so
/// the wheel, tray and monitors come up first, checks once an hour, and stores dated zips in
/// Documents\Adawat Backups. Old automatic backups beyond the keep limit are removed; manual
/// backups and safety copies are never touched.
/// </summary>
public static class AutoBackup
{
    private static DispatcherTimer? _timer;
    private static DispatcherTimer? _startupTimer;
    private static volatile bool _running;
    private static volatile bool _suspended;

    /// <summary>Raised on the UI thread after an automatic backup finishes or fails.</summary>
    public static event Action? Changed;

    public static bool IsRunning => _running;

    /// <summary>Stops new automatic backups and prevents a finishing one from saving settings; used during restore.</summary>
    public static void Suspend() => _suspended = true;

    public static void Resume() => _suspended = false;

    /// <summary>Waits (up to 90 seconds) for an automatic backup that is already running to finish.</summary>
    public static async Task WaitForIdleAsync()
    {
        var deadline = DateTime.UtcNow.AddSeconds(90);
        while (_running && DateTime.UtcNow < deadline) await Task.Delay(150).ConfigureAwait(true);
    }

    public static void Start()
    {
        if (_timer != null) return;
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromHours(1) };
        _timer.Tick += (_, _) => _ = RunIfDueAsync();
        _timer.Start();
        _startupTimer = new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromSeconds(20) };
        _startupTimer.Tick += (_, _) => { _startupTimer?.Stop(); _ = RunIfDueAsync(); };
        _startupTimer.Start();
    }

    public static void Stop()
    {
        _timer?.Stop();
        _timer = null;
        _startupTimer?.Stop();
        _startupTimer = null;
    }

    /// <summary>
    /// Runs one automatic backup when enabled and due (or always when <paramref name="force"/> is set
    /// while enabled). Concurrent calls are ignored. Returns the archive path on success.
    /// </summary>
    public static async Task<string?> RunIfDueAsync(bool force = false)
    {
        if (_suspended) return null;
        var settings = Settings.Current;
        if (!settings.BackupAutoEnabled) return null;
        _startupTimer?.Stop();
        if (_running) return null;
        if (!force && !BackupRuntime.IsAutoBackupDue(settings.BackupLastAutoUtc, DateTimeOffset.UtcNow, settings.BackupAutoDays)) return null;

        _running = true;
        string? result = null;
        try
        {
            var folder = BackupRuntime.BackupsFolder;
            Directory.CreateDirectory(folder);
            var basePath = Path.Combine(folder, BackupRuntime.AutoFileName(DateTimeOffset.Now));
            var stem = Path.Combine(folder, Path.GetFileNameWithoutExtension(basePath));
            var candidate = basePath;
            var suffix = 1;
            while (File.Exists(candidate)) candidate = stem + $"-{suffix++}.zip";
            var includeModels = settings.BackupIncludeModels;
            await Task.Run(() => BackupRuntime.Service.CreateAsync(candidate, includeModels)).ConfigureAwait(false);
            result = candidate;
            Prune(folder, settings.BackupAutoKeep);
            var doneUtc = DateTimeOffset.UtcNow.ToString("o");
            Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
            {
                // A restore may have started while the backup ran; never overwrite restored settings.
                if (_suspended) return;
                Settings.Current.BackupLastAutoUtc = doneUtc;
                Settings.Current.Save();
                Changed?.Invoke();
            }));
        }
        catch (Exception ex)
        {
            Log.Write($"automatic backup failed: {ex.Message}");
            Application.Current?.Dispatcher.BeginInvoke(new Action(() => Changed?.Invoke()));
        }
        finally
        {
            _running = false;
        }
        return result;
    }

    private static void Prune(string folder, int keep)
    {
        try
        {
            var auto = Directory.EnumerateFiles(folder, "Adawat-auto-*.zip")
                .Select(path => (Path: path, LastWriteUtc: File.GetLastWriteTimeUtc(path)))
                .ToList();
            foreach (var old in BackupRuntime.AutoBackupsToPrune(auto, keep))
            {
                try { File.Delete(old); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
