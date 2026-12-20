namespace Adawat.Core;

/// <summary>Where results go and what they are called. Originals are never changed.</summary>
public static class Output
{
    public static string Directory(string source)
    {
        switch (Settings.Current.OutputLocation)
        {
            case OutputLocation.Downloads: return Downloads;
            case OutputLocation.Desktop: return DesktopFolder;
        }
        var parent = Path.GetDirectoryName(Path.GetFullPath(source)) ?? Downloads;
        return IsWritable(parent) ? parent : Downloads;
    }

    public static string Downloads =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

    private static string DesktopFolder => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    /// <summary>A free path named after <paramref name="source"/>, with a new extension and optional suffix.</summary>
    public static string PathFor(string source, string extension, string? suffix = null)
    {
        var name = Path.GetFileNameWithoutExtension(source);
        if (name.EndsWith(".tar", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
        if (suffix != null) name = $"{name} {suffix}";
        return Unique(Path.Combine(Directory(source), $"{name}.{extension}"));
    }

    /// <summary>A free path called <paramref name="name"/> in the output folder for <paramref name="source"/>.</summary>
    public static string Named(string name, string source) => Unique(Path.Combine(Directory(source), name));

    /// <summary>Appends " 2", " 3"… until the name is free.</summary>
    public static string Unique(string path)
    {
        if (!File.Exists(path) && !System.IO.Directory.Exists(path)) return path;
        var folder = Path.GetDirectoryName(path)!;
        var ext = Path.GetExtension(path);
        var stem = Path.GetFileNameWithoutExtension(path);
        for (var index = 2; ; index++)
        {
            var candidate = Path.Combine(folder, $"{stem} {index}{ext}");
            if (!File.Exists(candidate) && !System.IO.Directory.Exists(candidate)) return candidate;
        }
    }

    /// <summary>A scratch folder that is removed when disposed.</summary>
    public static TempFolder Temp() => new();

    private static readonly object TempGate = new();
    private static readonly HashSet<string> ActiveTempFolders = new(StringComparer.OrdinalIgnoreCase);
    private static long _lastTempCleanupTicks = -3_600_000;

    internal static void RegisterTempFolder(string path)
    {
        lock (TempGate) ActiveTempFolders.Add(Path.GetFullPath(path));
    }

    internal static void UnregisterTempFolder(string path)
    {
        lock (TempGate) ActiveTempFolders.Remove(Path.GetFullPath(path));
    }

    public static void MaybeCleanStaleTemp()
    {
        var now = Environment.TickCount64;
        var last = Volatile.Read(ref _lastTempCleanupTicks);
        if (now - last < 3_600_000) return;
        if (Interlocked.CompareExchange(ref _lastTempCleanupTicks, now, last) != last) return;
        CleanStaleTemp();
    }

    /// <summary>Best-effort removal of stale scratch files left by crashes or earlier sessions. Never throws.</summary>
    public static void CleanStaleTemp()
    {
        try
        {
            var root = Path.Combine(Path.GetTempPath(), "Adawat");
            if (System.IO.Directory.Exists(root))
            {
                var now = DateTime.UtcNow;
                var staleFolders = now.AddHours(-24);
                var staleScreenshots = now.AddDays(-7);
                foreach (var dir in System.IO.Directory.GetDirectories(root))
                {
                    try
                    {
                        var full = Path.GetFullPath(dir);
                        lock (TempGate) { if (ActiveTempFolders.Contains(full)) continue; }
                        if (System.IO.Directory.GetLastWriteTimeUtc(dir) > staleFolders) continue;
                        System.IO.Directory.Delete(dir, recursive: true);
                    }
                    catch { }
                }
                foreach (var file in System.IO.Directory.GetFiles(root))
                {
                    try
                    {
                        var name = Path.GetFileName(file);
                        DateTime cutoff;
                        if (name.StartsWith("Screenshot_", StringComparison.OrdinalIgnoreCase)) cutoff = staleScreenshots;
                        else if (name.StartsWith("preview-", StringComparison.OrdinalIgnoreCase)) cutoff = staleFolders;
                        else continue;
                        if (File.GetLastWriteTimeUtc(file) <= cutoff) File.Delete(file);
                    }
                    catch { }
                }
            }

            // Crash leftovers written directly under %TEMP% by restore staging and the sensor helper.
            var temp = Path.GetTempPath();
            var tempCutoff = DateTime.UtcNow.AddHours(-24);
            foreach (var dir in System.IO.Directory.GetDirectories(temp, "adawat-restore-*"))
            {
                try
                {
                    if (System.IO.Directory.GetLastWriteTimeUtc(dir) <= tempCutoff) System.IO.Directory.Delete(dir, recursive: true);
                }
                catch { }
            }
            foreach (var file in System.IO.Directory.GetFiles(temp, "adawat-sensors-*.xml"))
            {
                try
                {
                    if (File.GetLastWriteTimeUtc(file) <= tempCutoff) File.Delete(file);
                }
                catch { }
            }
        }
        catch { }
    }

    private static bool IsWritable(string folder)
    {
        try
        {
            var probe = Path.Combine(folder, $".adawat-{Guid.NewGuid():N}");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}

public sealed class TempFolder : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Adawat", Guid.NewGuid().ToString("N"));

    public TempFolder()
    {
        Directory.CreateDirectory(Path);
        Output.RegisterTempFolder(Path);
        Output.MaybeCleanStaleTemp();
    }

    public string File(string name) => System.IO.Path.Combine(Path, name);

    public void Dispose()
    {
        Output.UnregisterTempFolder(Path);
        try { Directory.Delete(Path, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
