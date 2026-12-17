using System.Globalization;

namespace Adawat.Core.Backup;

/// <summary>
/// Shared backup engine and the rules for the optional automatic backups. The app keeps the
/// service here so Settings and the periodic automatic backup use the same roots; tests can
/// point it at temporary folders with <see cref="Use"/>.
/// </summary>
public static class BackupRuntime
{
    private static BackupService _service = new();
    private static string _backupsFolder = DefaultBackupsFolder;

    /// <summary>Documents\Adawat Backups on the current user's profile.</summary>
    public static string DefaultBackupsFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Adawat Backups");

    public static BackupService Service => _service;

    /// <summary>Where manual safety copies and automatic backups are written.</summary>
    public static string BackupsFolder => _backupsFolder;

    /// <summary>
    /// True from the moment a restore starts applying changes until the restart. Settings writes are
    /// ignored meanwhile so the old in-memory settings cannot overwrite the restored settings file.
    /// </summary>
    public static bool IsRestoring { get; set; }

    /// <summary>Replaces the shared service and (optionally) the backups folder; used by tests and snapshots.</summary>
    public static void Use(BackupService service, string? backupsFolder = null)
    {
        _service = service;
        _backupsFolder = string.IsNullOrWhiteSpace(backupsFolder) ? DefaultBackupsFolder : Path.GetFullPath(backupsFolder);
    }

    public static void Reset()
    {
        _service = new BackupService();
        _backupsFolder = DefaultBackupsFolder;
        IsRestoring = false;
    }

    public static string AutoFileName(DateTimeOffset localTime) => $"Adawat-auto-{localTime:yyyyMMdd-HHmmss}.zip";

    public static string SafetyFileName(DateTimeOffset localTime) => $"pre-restore-{localTime:yyyyMMdd-HHmmss}.zip";

    /// <summary>True when no automatic backup has run yet or the last one is at least <paramref name="everyDays"/> old.</summary>
    public static bool IsAutoBackupDue(string? lastAutoUtc, DateTimeOffset nowUtc, int everyDays)
    {
        var days = everyDays is 1 or 7 or 30 ? everyDays : 7;
        if (string.IsNullOrWhiteSpace(lastAutoUtc)) return true;
        if (!DateTimeOffset.TryParse(lastAutoUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var last)) return true;
        var elapsed = nowUtc - last.ToUniversalTime();
        return elapsed >= TimeSpan.FromDays(days);
    }

    /// <summary>Returns the oldest automatic backup paths beyond the newest <paramref name="keep"/> files.</summary>
    public static IReadOnlyList<string> AutoBackupsToPrune(IEnumerable<(string Path, DateTime LastWriteUtc)> autoBackups, int keep)
    {
        var limit = Math.Clamp(keep, 1, 50);
        return autoBackups
            .OrderByDescending(backup => backup.LastWriteUtc)
            .ThenByDescending(backup => backup.Path, StringComparer.OrdinalIgnoreCase)
            .Skip(limit)
            .Select(backup => backup.Path)
            .ToList();
    }
}
