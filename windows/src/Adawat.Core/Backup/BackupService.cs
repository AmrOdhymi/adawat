using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Adawat.Core.Backup;

/// <summary>The three data sets a backup carries. The values are also the folder names inside the archive.</summary>
public static class BackupCategories
{
    public const string AppData = "appdata";
    public const string SpellCheck = "spellcheck";
    public const string TranslationModels = "translation-models";
}

/// <summary>One data set inside a backup with its uncompressed size and file count.</summary>
public sealed record BackupCategoryInfo(string Id, string Title, long SizeBytes, int FileCount);

/// <summary>One file recorded in the manifest with its uncompressed size and SHA-256.</summary>
public sealed record BackupEntry(string Path, string Category, long Size, string Sha256);

/// <summary>The JSON document stored as manifest.json at the root of every backup archive.</summary>
public sealed class BackupManifest
{
    public string Format { get; set; } = BackupService.FormatName;
    public int Version { get; set; } = BackupService.FormatVersion;
    public string AppVersion { get; set; } = "";
    public DateTimeOffset CreatedUtc { get; set; }
    public bool IncludeTranslationModels { get; set; }
    public List<BackupCategoryInfo> Categories { get; set; } = [];
    public List<BackupEntry> Entries { get; set; } = [];
}

public sealed record BackupProgress(string Stage, string Detail, long BytesDone, long BytesTotal)
{
    public double Fraction => BytesTotal <= 0 ? 1 : Math.Clamp((double)BytesDone / BytesTotal, 0, 1);
}

public sealed record BackupInfo(string ArchivePath, long ArchiveBytes, int FileCount, long SourceBytes, bool IncludeTranslationModels, DateTimeOffset CreatedUtc);

public sealed record BackupInspection(string ArchivePath, long ArchiveBytes, BackupManifest Manifest);

public sealed record BackupRestoreResult(BackupManifest Manifest, int FilesRestored, long BytesRestored, string? SafetyBackupPath);

/// <summary>A user-facing backup problem: wrong file, damaged archive, checksum mismatch or a failed safety copy.</summary>
public sealed class BackupException : Exception
{
    public BackupException(string message) : base(message) { }
    public BackupException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>
/// Creates and restores comprehensive Adawat backups. A backup is a zip archive that mirrors the
/// app data folder (settings, notes, clipboard, music, network history, shortcuts and so on), the
/// downloaded spell-check dictionaries and user words, and optionally the downloaded translation
/// models. Caches, logs, temporary files and partial downloads are never included. Restoring
/// verifies every file against the manifest before touching anything, saves a safety backup first
/// and then replaces only the categories that exist in the archive.
/// </summary>
public sealed class BackupService
{
    public const string FormatName = "adawat-backup";
    public const int FormatVersion = 1;

    private const string ManifestEntryName = "manifest.json";
    private const string DataPrefix = "data/";
    private const string BackupFolderName = "Backups";

    private static readonly JsonSerializerOptions ManifestJson = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public string AppDataRoot { get; }
    public string LocalRoot { get; }
    public string SpellCheckRoot { get; }
    public string ModelsRoot { get; }

    public BackupService(string? appDataRoot = null, string? localRoot = null)
    {
        AppDataRoot = Path.GetFullPath(appDataRoot ?? ResolveProfileFolder());
        var local = localRoot ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Adawat");
        LocalRoot = Path.GetFullPath(local);
        SpellCheckRoot = Path.Combine(LocalRoot, "SpellCheck");
        ModelsRoot = Path.Combine(LocalRoot, "Translation", "Models");
    }

    private static string ResolveProfileFolder()
    {
        var profile = Environment.GetEnvironmentVariable("ADAWAT_PROFILE_DIR");
        return string.IsNullOrWhiteSpace(profile)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Adawat")
            : Path.GetFullPath(profile);
    }

    public static bool IsKnownCategory(string? id) => id is BackupCategories.AppData or BackupCategories.SpellCheck or BackupCategories.TranslationModels;

    private static IReadOnlyList<string> CategoriesFor(bool includeModels) => includeModels
        ? [BackupCategories.AppData, BackupCategories.SpellCheck, BackupCategories.TranslationModels]
        : [BackupCategories.AppData, BackupCategories.SpellCheck];

    public static string TitleOf(string id) => id switch
    {
        BackupCategories.AppData => "Settings, notes, clipboard and app data",
        BackupCategories.SpellCheck => "Spell-check dictionaries and user words",
        BackupCategories.TranslationModels => "Translation models",
        _ => id,
    };

    /// <summary>Returns the size and file count of each category as it is right now, without writing anything.</summary>
    public IReadOnlyList<BackupCategoryInfo> Describe(bool includeModels)
    {
        var result = new List<BackupCategoryInfo>();
        foreach (var category in CategoriesFor(includeModels))
        {
            long size = 0;
            var count = 0;
            foreach (var (_, full) in EnumerateCategory(category, includeModels))
            {
                try
                {
                    var info = new FileInfo(full);
                    if (!info.Exists) continue;
                    size += info.Length;
                    count++;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            result.Add(new BackupCategoryInfo(category, TitleOf(category), size, count));
        }
        return result;
    }

    /// <summary>Reads and validates the manifest without extracting anything.</summary>
    public BackupInspection Inspect(string archivePath)
    {
        if (string.IsNullOrWhiteSpace(archivePath)) throw new BackupException("Choose a backup file.");
        var full = Path.GetFullPath(archivePath);
        if (!File.Exists(full)) throw new BackupException("The backup file was not found.");
        try
        {
            using var stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            var manifest = ParseManifest(zip);
            return new BackupInspection(full, new FileInfo(full).Length, manifest);
        }
        catch (BackupException) { throw; }
        catch (InvalidDataException ex) { throw new BackupException("This file is not a valid backup archive (it may be damaged or not a zip file).", ex); }
        catch (IOException ex) { throw new BackupException("Could not read the backup file: " + ex.Message, ex); }
    }

    /// <summary>Compresses the selected data to <paramref name="archivePath"/>, replacing any existing file there.</summary>
    public async Task<BackupInfo> CreateAsync(string archivePath, bool includeModels, IProgress<BackupProgress>? progress = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(archivePath)) throw new BackupException("Choose a file name for the backup.");
        var fullArchive = Path.GetFullPath(archivePath);
        var folder = Path.GetDirectoryName(fullArchive);
        if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);

        var files = new List<(string Category, string Relative, string Full)>();
        var categories = CategoriesFor(includeModels);
        foreach (var category in categories)
            foreach (var item in EnumerateCategory(category, includeModels))
                files.Add((category, item.Relative, item.Full));

        var totalBytes = 0L;
        foreach (var file in files)
        {
            try { totalBytes += new FileInfo(file.Full).Length; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        var createdUtc = DateTimeOffset.UtcNow;
        var appVersion = typeof(BackupService).Assembly.GetName().Version?.ToString() ?? "";
        var temp = fullArchive + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var entries = new List<BackupEntry>();
        var done = 0L;
        progress?.Report(new BackupProgress("compressing", "", 0, totalBytes));
        try
        {
            await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 131072, useAsync: true))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var file in files)
                {
                    ct.ThrowIfCancellationRequested();
                    FileStream input;
                    try
                    {
                        input = new FileStream(file.Full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 131072, useAsync: true);
                    }
                    catch (FileNotFoundException) { continue; }
                    catch (DirectoryNotFoundException) { continue; }

                    await using (input)
                    {
                        var archiveName = DataPrefix + file.Category + "/" + file.Relative;
                        var entry = zip.CreateEntry(archiveName, CompressionLevel.Fastest);
                        try { entry.LastWriteTime = ClampZipTime(File.GetLastWriteTimeUtc(file.Full)); }
                        catch (IOException) { }
                        long entryBytes = 0;
                        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                        await using (var output = entry.Open())
                        {
                            var buffer = new byte[131072];
                            int read;
                            while ((read = await input.ReadAsync(buffer, ct)) > 0)
                            {
                                hash.AppendData(buffer, 0, read);
                                await output.WriteAsync(buffer.AsMemory(0, read), ct);
                                entryBytes += read;
                                done += read;
                                progress?.Report(new BackupProgress("compressing", file.Relative, done, totalBytes));
                            }
                        }
                        entries.Add(new BackupEntry(archiveName, file.Category, entryBytes, Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant()));
                    }
                }

                var manifest = new BackupManifest
                {
                    Format = FormatName,
                    Version = FormatVersion,
                    AppVersion = appVersion,
                    CreatedUtc = createdUtc,
                    IncludeTranslationModels = includeModels,
                    Categories = BuildCategorySummary(categories, entries),
                    Entries = entries,
                };
                var manifestEntry = zip.CreateEntry(ManifestEntryName, CompressionLevel.Optimal);
                await using var manifestStream = manifestEntry.Open();
                await JsonSerializer.SerializeAsync(manifestStream, manifest, ManifestJson, ct);
            }

            File.Move(temp, fullArchive, overwrite: true);
            progress?.Report(new BackupProgress("done", fullArchive, totalBytes, totalBytes));
            return new BackupInfo(fullArchive, new FileInfo(fullArchive).Length, entries.Count, entries.Sum(e => e.Size), includeModels, createdUtc);
        }
        catch
        {
            try { if (File.Exists(temp)) File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
    }

    /// <summary>
    /// Restores a backup over the current data. When <paramref name="safetyBackupPath"/> is given, the
    /// current data is saved there before anything is replaced. Every archive file is verified against
    /// the manifest first, so a damaged archive never changes the current data.
    /// </summary>
    public async Task<BackupRestoreResult> RestoreAsync(string archivePath, string? safetyBackupPath = null, IProgress<BackupProgress>? progress = null, CancellationToken ct = default)
    {
        progress?.Report(new BackupProgress("inspecting", "", 0, 1));
        var inspection = Inspect(archivePath);
        var manifest = inspection.Manifest;
        var included = manifest.Categories.Select(c => c.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var staging = Path.Combine(Path.GetTempPath(), "adawat-restore-" + Guid.NewGuid().ToString("N"));

        try
        {
            try
            {
                await VerifyAndStageAsync(inspection.ArchivePath, manifest, staging, progress, ct).ConfigureAwait(false);
            }
            catch (InvalidDataException ex)
            {
                throw new BackupException("The backup archive is damaged or is not a valid zip file.", ex);
            }

            string? safetyPath = null;
            if (!string.IsNullOrWhiteSpace(safetyBackupPath))
            {
                try
                {
                    var relay = progress == null ? null : new StageRelay(progress, "safety");
                    var safety = await CreateAsync(safetyBackupPath!, includeModels: true, relay, ct).ConfigureAwait(false);
                    safetyPath = safety.ArchivePath;
                }
                catch (OperationCanceledException) { throw; }
                catch (BackupException) { throw; }
                catch (Exception ex) { throw new BackupException("Could not save a safety copy of your current data: " + ex.Message, ex); }
            }

            progress?.Report(new BackupProgress("applying", "", 0, 1));
            var restoredFiles = 0;
            long restoredBytes = 0;
            foreach (var category in manifest.Categories)
            {
                ct.ThrowIfCancellationRequested();
                var staged = Path.Combine(staging, category.Id);
                ApplyCategory(category.Id, staged, inspection.ArchivePath, safetyPath, ref restoredFiles, ref restoredBytes);
            }

            progress?.Report(new BackupProgress("done", "", 1, 1));
            return new BackupRestoreResult(manifest, restoredFiles, restoredBytes, safetyPath);
        }
        finally
        {
            try { if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static async Task VerifyAndStageAsync(string archivePath, BackupManifest manifest, string staging, IProgress<BackupProgress>? progress, CancellationToken ct)
    {
        Directory.CreateDirectory(staging);
        using var stream = new FileStream(archivePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        var expected = new Dictionary<string, BackupEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in manifest.Entries) expected[entry.Path] = entry;

        var zipEntries = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in zip.Entries)
        {
            if (entry.FullName == ManifestEntryName) continue;
            if (!expected.ContainsKey(entry.FullName)) throw new BackupException("The backup contains a file that is not listed in its manifest.");
            if (!zipEntries.TryAdd(entry.FullName, entry)) throw new BackupException("The backup contains duplicate entries.");
        }

        var total = manifest.Entries.Sum(e => e.Size);
        var done = 0L;
        foreach (var entry in manifest.Entries)
        {
            ct.ThrowIfCancellationRequested();
            if (!zipEntries.TryGetValue(entry.Path, out var zipEntry)) throw new BackupException($"The backup is missing {entry.Path}.");
            if (zipEntry.Length != entry.Size) throw new BackupException($"The backup file {entry.Path} does not match the size recorded in its manifest.");
            if (!TryParseEntryPath(entry.Path, out var category, out var relative)) throw new BackupException("The backup contains an invalid file path.");

            var destination = Path.Combine(staging, category, relative.Replace('/', Path.DirectorySeparatorChar));
            var destinationFolder = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(destinationFolder)) Directory.CreateDirectory(destinationFolder);

            long copied = 0;
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using (var input = zipEntry.Open())
            await using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072, useAsync: true))
            {
                var buffer = new byte[131072];
                int read;
                while ((read = await input.ReadAsync(buffer, ct)) > 0)
                {
                    copied += read;
                    if (copied > entry.Size) throw new BackupException($"The backup file {entry.Path} is larger than recorded in its manifest.");
                    hash.AppendData(buffer, 0, read);
                    await output.WriteAsync(buffer.AsMemory(0, read), ct);
                }
            }
            if (copied != entry.Size) throw new BackupException($"The backup file {entry.Path} does not match the size recorded in its manifest.");
            var sha = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
            if (!string.Equals(sha, entry.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new BackupException($"Checksum mismatch for {entry.Path}. The backup is damaged or was modified.");
            done += copied;
            progress?.Report(new BackupProgress("verifying", relative, done, total));
        }
    }

    private void ApplyCategory(string category, string stagedDir, string archivePath, string? safetyPath, ref int restoredFiles, ref long restoredBytes)
    {
        var root = category switch
        {
            BackupCategories.AppData => AppDataRoot,
            BackupCategories.SpellCheck => SpellCheckRoot,
            BackupCategories.TranslationModels => ModelsRoot,
            _ => throw new BackupException("The backup lists an unknown data category."),
        };
        Directory.CreateDirectory(root);
        ClearCategory(root, category, archivePath, safetyPath);
        if (!Directory.Exists(stagedDir)) return;
        foreach (var source in Directory.EnumerateFiles(stagedDir, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(stagedDir, source);
            var destination = Path.Combine(root, relative);
            var folder = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            File.Copy(source, destination, overwrite: true);
            try { File.SetLastWriteTimeUtc(destination, File.GetLastWriteTimeUtc(source)); } catch (IOException) { }
            restoredFiles++;
            restoredBytes += new FileInfo(destination).Length;
        }
    }

    private static void ClearCategory(string root, string category, string archivePath, string? safetyPath)
    {
        if (!Directory.Exists(root)) return;
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (IsPreserved(category, relative)) continue;
            if (IsSamePath(file, archivePath) || IsSamePath(file, safetyPath)) continue;
            try
            {
                File.SetAttributes(file, FileAttributes.Normal);
                File.Delete(file);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        foreach (var dir in Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories).OrderByDescending(d => d.Length))
        {
            var relative = Path.GetRelativePath(root, dir).Replace('\\', '/');
            if (IsPreserved(category, relative)) continue;
            try
            {
                if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static bool IsPreserved(string category, string relative)
    {
        var first = relative.Split('/')[0];
        return category switch
        {
            BackupCategories.AppData => first.Equals("WebView2", StringComparison.OrdinalIgnoreCase)
                || first.Equals(BackupFolderName, StringComparison.OrdinalIgnoreCase)
                || first.Equals("adawat.log", StringComparison.OrdinalIgnoreCase)
                || first.StartsWith("adawat.log.", StringComparison.OrdinalIgnoreCase)
                || first.Equals("debug-drag", StringComparison.OrdinalIgnoreCase),
            BackupCategories.TranslationModels => first.Equals(".downloads", StringComparison.OrdinalIgnoreCase),
            _ => false,
        };
    }

    private IEnumerable<(string Relative, string Full)> EnumerateCategory(string category, bool includeModels)
    {
        var root = category switch
        {
            BackupCategories.AppData => AppDataRoot,
            BackupCategories.SpellCheck => SpellCheckRoot,
            BackupCategories.TranslationModels when includeModels => ModelsRoot,
            _ => throw new ArgumentException("Unknown backup category.", nameof(category)),
        };
        if (!Directory.Exists(root)) return [];
        var list = new List<(string Relative, string Full)>();
        IEnumerable<string> files;
        try { files = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories); }
        catch (IOException) { return list; }
        catch (UnauthorizedAccessException) { return list; }
        foreach (var full in files)
        {
            var relative = Path.GetRelativePath(root, full).Replace('\\', '/');
            if (IsExcludedFromBackup(category, relative)) continue;
            list.Add((relative, full));
        }
        list.Sort((a, b) => string.CompareOrdinal(a.Relative, b.Relative));
        return list;
    }

    private static bool IsExcludedFromBackup(string category, string relative)
    {
        var first = relative.Split('/')[0];
        if (relative.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) || relative.Contains(".tmp-", StringComparison.OrdinalIgnoreCase)) return true;
        return category switch
        {
            BackupCategories.AppData => first.Equals("WebView2", StringComparison.OrdinalIgnoreCase)
                || first.Equals(BackupFolderName, StringComparison.OrdinalIgnoreCase)
                || first.Equals("adawat.log", StringComparison.OrdinalIgnoreCase)
                || first.StartsWith("adawat.log.", StringComparison.OrdinalIgnoreCase)
                || first.Equals("debug-drag", StringComparison.OrdinalIgnoreCase),
            BackupCategories.TranslationModels => first.Equals(".downloads", StringComparison.OrdinalIgnoreCase)
                || relative.EndsWith(".part", StringComparison.OrdinalIgnoreCase),
            _ => false,
        };
    }

    private static BackupManifest ParseManifest(ZipArchive zip)
    {
        var entry = zip.Entries.FirstOrDefault(e => e.FullName == ManifestEntryName);
        if (entry == null) throw new BackupException("This file is not an Adawat backup (manifest.json is missing).");
        BackupManifest? manifest;
        try
        {
            using var stream = entry.Open();
            manifest = JsonSerializer.Deserialize<BackupManifest>(stream, ManifestJson);
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or IOException)
        {
            throw new BackupException("The backup manifest is damaged or unreadable.", ex);
        }
        if (manifest == null) throw new BackupException("This file is not an Adawat backup (the manifest is empty).");
        if (!string.Equals(manifest.Format, FormatName, StringComparison.Ordinal)) throw new BackupException("This file is not an Adawat backup.");
        if (manifest.Version < 1) throw new BackupException("The backup manifest has an invalid version.");
        if (manifest.Version > FormatVersion) throw new BackupException("This backup was made by a newer version of Adawat. Update Adawat and try again.");
        manifest.Categories ??= [];
        manifest.Entries ??= [];

        var categoryIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var category in manifest.Categories)
        {
            if (category == null || !IsKnownCategory(category.Id)) throw new BackupException("The backup lists an unknown data category.");
            if (!categoryIds.Add(category.Id)) throw new BackupException("The backup lists a data category twice.");
            if (category.SizeBytes < 0 || category.FileCount < 0) throw new BackupException("The backup manifest has invalid category sizes.");
        }
        if (!categoryIds.Contains(BackupCategories.AppData)) throw new BackupException("The backup does not contain the main Adawat data.");
        if (!manifest.IncludeTranslationModels && categoryIds.Contains(BackupCategories.TranslationModels))
            throw new BackupException("The backup manifest is inconsistent about translation models.");

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var totals = new Dictionary<string, (long Size, int Count)>(StringComparer.OrdinalIgnoreCase);
        var normalizedEntries = new List<BackupEntry>(manifest.Entries.Count);
        foreach (var entryInfo in manifest.Entries)
        {
            if (entryInfo == null || !TryParseEntryPath(entryInfo.Path, out var category, out _))
                throw new BackupException("The backup contains an invalid file path.");
            if (!string.Equals(category, entryInfo.Category, StringComparison.OrdinalIgnoreCase))
                throw new BackupException("The backup manifest has inconsistent file categories.");
            if (!seen.Add(entryInfo.Path)) throw new BackupException("The backup lists a file twice.");
            if (entryInfo.Size < 0 || !IsSha256(entryInfo.Sha256)) throw new BackupException("The backup manifest has invalid file metadata.");
            totals.TryGetValue(category, out var total);
            totals[category] = (total.Size + entryInfo.Size, total.Count + 1);
            normalizedEntries.Add(entryInfo with { Category = category, Sha256 = entryInfo.Sha256.ToLowerInvariant() });
        }
        foreach (var category in manifest.Categories)
        {
            totals.TryGetValue(category.Id, out var total);
            if (total.Count != category.FileCount || total.Size != category.SizeBytes)
                throw new BackupException("The backup manifest file list does not match its summary.");
        }
        manifest.Categories = manifest.Categories
            .Select(c => new BackupCategoryInfo(CanonicalCategory(c.Id), TitleOf(c.Id), c.SizeBytes, c.FileCount))
            .ToList();
        manifest.Entries = normalizedEntries;
        return manifest;
    }

    private static bool TryParseEntryPath(string? path, out string category, out string relative)
    {
        category = "";
        relative = "";
        if (string.IsNullOrEmpty(path) || !path.StartsWith(DataPrefix, StringComparison.Ordinal)) return false;
        var rest = path[DataPrefix.Length..];
        var slash = rest.IndexOf('/');
        if (slash <= 0 || slash >= rest.Length - 1) return false;
        var id = rest[..slash];
        if (!IsKnownCategory(id)) return false;
        var rel = rest[(slash + 1)..];
        if (!IsSafeRelativePath(rel)) return false;
        category = CanonicalCategory(id);
        relative = rel;
        return true;
    }

    private static bool IsSafeRelativePath(string relative)
    {
        if (relative.Length == 0 || relative.Length > 400) return false;
        if (relative.StartsWith('/') || relative.StartsWith('\\') || relative.Contains(':')) return false;
        var invalid = Path.GetInvalidFileNameChars();
        var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
        };
        foreach (var part in relative.Split('/'))
        {
            if (part.Length == 0 || part == "." || part == "..") return false;
            if (part.EndsWith(' ') || part.EndsWith('.')) return false;
            if (part.IndexOfAny(invalid) >= 0) return false;
            var stem = part.Split('.')[0];
            if (reserved.Contains(stem)) return false;
        }
        return true;
    }

    private static bool IsSha256(string? value)
    {
        if (value == null || value.Length != 64) return false;
        foreach (var c in value)
            if (!Uri.IsHexDigit(c)) return false;
        return true;
    }

    private static string CanonicalCategory(string id) => id.ToLowerInvariant() switch
    {
        BackupCategories.AppData => BackupCategories.AppData,
        BackupCategories.SpellCheck => BackupCategories.SpellCheck,
        BackupCategories.TranslationModels => BackupCategories.TranslationModels,
        _ => id,
    };

    private static List<BackupCategoryInfo> BuildCategorySummary(IReadOnlyList<string> categories, IReadOnlyList<BackupEntry> entries)
    {
        var result = new List<BackupCategoryInfo>(categories.Count);
        foreach (var category in categories)
        {
            long size = 0;
            var count = 0;
            foreach (var entry in entries)
            {
                if (!string.Equals(entry.Category, category, StringComparison.OrdinalIgnoreCase)) continue;
                size += entry.Size;
                count++;
            }
            result.Add(new BackupCategoryInfo(category, TitleOf(category), size, count));
        }
        return result;
    }

    private static DateTimeOffset ClampZipTime(DateTime utc)
    {
        var min = new DateTime(1980, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var max = new DateTime(2107, 12, 31, 23, 59, 58, DateTimeKind.Utc);
        if (utc < min) utc = min;
        if (utc > max) utc = max;
        return new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc));
    }

    private static bool IsSamePath(string path, string? other)
    {
        if (string.IsNullOrEmpty(other)) return false;
        try { return string.Equals(Path.GetFullPath(path), Path.GetFullPath(other), StringComparison.OrdinalIgnoreCase); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return false; }
    }

    /// <summary>Forwards progress under a different stage name so the UI can say a safety copy is being written.</summary>
    private sealed class StageRelay(IProgress<BackupProgress> inner, string stage) : IProgress<BackupProgress>
    {
        public void Report(BackupProgress value) => inner.Report(value with { Stage = stage });
    }
}
