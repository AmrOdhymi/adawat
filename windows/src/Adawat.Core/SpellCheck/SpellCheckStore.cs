using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using WeCantSpell.Hunspell;

namespace Adawat.Core.SpellCheck;

public sealed record SpellDownloadProgress(string PackId, string Stage, long BytesReceived, long TotalBytes)
{
    public double Progress => TotalBytes <= 0 ? 0 : Math.Clamp((double)BytesReceived / TotalBytes, 0, 1);
}

public sealed record SpellImportResult(SpellDictionaryInfo Info, int WordCount);

/// <summary>One dictionary known to the spell-check store: bundled, downloaded or imported.</summary>
public sealed class SpellDictionaryInfo
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string NativeName { get; init; } = "";
    public bool Rtl { get; init; }
    public SpellScript Script { get; init; }
    public string License { get; init; } = "";
    public string LicenseUrl { get; init; } = "";
    public string Source { get; init; } = "";
    public string Folder { get; init; } = "";
    public bool Bundled { get; init; }
    public bool Downloaded { get; init; }
    public bool Imported { get; init; }

    public string AffPath => Path.Combine(Folder, "index.aff");
    public string DicPath => Path.Combine(Folder, "index.dic");
    public string LicensePath => Path.Combine(Folder, "license.txt");
    public bool Installed => File.Exists(AffPath) && File.Exists(DicPath);
    public bool CanRemove => Installed && !Bundled && (Downloaded || Imported);
    public string DisplayName => string.Equals(Name, NativeName, StringComparison.Ordinal) ? Name : $"{Name} · {NativeName}";

    public long SizeBytes
    {
        get
        {
            long size = 0;
            foreach (var path in new[] { AffPath, DicPath, LicensePath })
            {
                try { if (File.Exists(path)) size += new FileInfo(path).Length; }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return size;
        }
    }
}

/// <summary>
/// Owns the spell-check dictionaries on disk. Bundled dictionaries live beside the app; downloaded
/// and imported ones live under the user's local Adawat folder, and user words live in simple text
/// files that stay readable and easy to back up.
/// </summary>
public sealed class SpellCheckStore
{
    private const string DefaultManifestRootName = "SpellCheck";

    public static string DefaultRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Adawat", DefaultManifestRootName);

    // The bundled dictionaries are copied beside the app by the project file.
    public static string DefaultBundledRoot => Path.Combine(AppContext.BaseDirectory, "Dictionaries");

    private static readonly JsonSerializerOptions MetaJson = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly HttpClient Http = new(new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All })
    {
        Timeout = TimeSpan.FromMinutes(10),
    };

    private readonly object _userGate = new();
    private readonly Dictionary<string, (DateTime Stamp, HashSet<string> Words)> _userCache = new(StringComparer.OrdinalIgnoreCase);

    public SpellCheckStore(string? root = null, string? bundledRoot = null)
    {
        Root = Path.GetFullPath(root ?? DefaultRoot);
        BundledRoot = Path.GetFullPath(bundledRoot ?? DefaultBundledRoot);
    }

    public string Root { get; }
    public string BundledRoot { get; }
    public string DictionariesRoot => Path.Combine(Root, "Dictionaries");
    public string UserRoot => Path.Combine(Root, "User");

    private static bool HasDictionary(string folder) =>
        File.Exists(Path.Combine(folder, "index.aff")) && File.Exists(Path.Combine(folder, "index.dic"));

    /// <summary>Every installed dictionary in display order: bundled, downloaded manifest, then imported.</summary>
    public IReadOnlyList<SpellDictionaryInfo> Installed()
    {
        var list = new List<SpellDictionaryInfo>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var bundled in SpellCheckCatalog.Bundled)
        {
            var folder = Path.Combine(BundledRoot, bundled.Id);
            if (!HasDictionary(folder)) continue;
            if (seen.Add(bundled.Id)) list.Add(FromBundled(bundled, folder));
        }
        foreach (var pack in SpellCheckCatalog.Downloadable)
        {
            var folder = Path.Combine(DictionariesRoot, pack.Id);
            if (!HasDictionary(folder)) continue;
            if (seen.Add(pack.Id)) list.Add(FromPack(pack, folder));
        }
        if (Directory.Exists(DictionariesRoot))
        {
            foreach (var dir in Directory.EnumerateDirectories(DictionariesRoot).OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase))
            {
                var id = Path.GetFileName(dir);
                if (string.IsNullOrEmpty(id) || id.StartsWith('.') || !HasDictionary(dir) || !seen.Add(id)) continue;
                list.Add(FromDisk(dir, id));
            }
        }
        return list;
    }

    /// <summary>Everything the dictionary manager shows: bundled, all manifest packs, and imported dictionaries.</summary>
    public IReadOnlyList<SpellDictionaryInfo> Catalog()
    {
        var list = new List<SpellDictionaryInfo>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var bundled in SpellCheckCatalog.Bundled)
        {
            var folder = Path.Combine(BundledRoot, bundled.Id);
            list.Add(HasDictionary(folder) ? FromBundled(bundled, folder) : FromBundledMissing(bundled, folder));
            seen.Add(bundled.Id);
        }
        foreach (var pack in SpellCheckCatalog.Downloadable)
        {
            var folder = Path.Combine(DictionariesRoot, pack.Id);
            list.Add(HasDictionary(folder) ? FromPack(pack, folder) : FromPackMissing(pack, folder));
            seen.Add(pack.Id);
        }
        if (Directory.Exists(DictionariesRoot))
        {
            foreach (var dir in Directory.EnumerateDirectories(DictionariesRoot).OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase))
            {
                var id = Path.GetFileName(dir);
                if (string.IsNullOrEmpty(id) || id.StartsWith('.') || !HasDictionary(dir) || !seen.Add(id)) continue;
                list.Add(FromDisk(dir, id));
            }
        }
        return list;
    }

    public SpellDictionaryInfo? FindInstalled(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        return Installed().FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public int UserWordCount(string languageId) => ReadUserWords(languageId).Count;

    /// <summary>Reads the user dictionary for a language. Lines starting with # are comments.</summary>
    public HashSet<string> ReadUserWords(string languageId)
    {
        var path = UserFilePath(languageId);
        lock (_userGate)
        {
            try
            {
                if (!File.Exists(path)) return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var stamp = File.GetLastWriteTimeUtc(path);
                if (_userCache.TryGetValue(path, out var cached) && cached.Stamp == stamp)
                    return new HashSet<string>(cached.Words, StringComparer.OrdinalIgnoreCase);
                var words = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var line in File.ReadLines(path, Encoding.UTF8))
                {
                    var word = line.Trim();
                    if (word.Length > 0 && !word.StartsWith('#')) words.Add(word);
                }
                _userCache[path] = (stamp, words);
                return new HashSet<string>(words, StringComparer.OrdinalIgnoreCase);
            }
            catch (IOException) { return new HashSet<string>(StringComparer.OrdinalIgnoreCase); }
            catch (UnauthorizedAccessException) { return new HashSet<string>(StringComparer.OrdinalIgnoreCase); }
        }
    }

    /// <summary>Adds a word to the language's user dictionary. Returns false when it is already present.</summary>
    public bool AddUserWord(string languageId, string word)
    {
        word = (word ?? "").Trim();
        if (word.Length == 0) return false;
        var path = UserFilePath(languageId);
        lock (_userGate)
        {
            try
            {
                Directory.CreateDirectory(UserRoot);
                if (ReadUserWords(languageId).Contains(word)) return false;
                var existing = File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : "";
                if (existing.Length > 0 && !existing.EndsWith('\n')) existing += Environment.NewLine;
                File.WriteAllText(path, existing + word + Environment.NewLine, new UTF8Encoding(false));
                _userCache.Remove(path);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }

    /// <summary>Removes a downloaded or imported dictionary. Bundled dictionaries cannot be removed.</summary>
    public bool Remove(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || SpellCheckCatalog.FindBundled(id) != null) return false;
        var safe = SafeId(id);
        if (!string.Equals(safe, id, StringComparison.OrdinalIgnoreCase)) return false;
        var root = Path.GetFullPath(DictionariesRoot);
        var full = Path.GetFullPath(Path.Combine(root, id));
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return false;
        if (!Directory.Exists(full)) return false;
        try
        {
            Directory.Delete(full, true);
            lock (_userGate) _userCache.Remove(UserFilePath(id));
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    /// <summary>
    /// Downloads a manifest pack to a temporary folder, verifies the size and SHA-256 of the affix,
    /// dictionary and license files, then moves it into place. Cancelling leaves no partial install.
    /// </summary>
    public async Task DownloadAsync(string packId, IProgress<SpellDownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        var pack = SpellCheckCatalog.FindPack(packId)
            ?? throw new ArgumentException($"Unknown dictionary '{packId}'.", nameof(packId));
        if (SpellCheckCatalog.FindBundled(pack.Id) != null) return;

        Directory.CreateDirectory(DictionariesRoot);
        var target = Path.Combine(DictionariesRoot, pack.Id);
        if (HasDictionary(target))
        {
            progress?.Report(new SpellDownloadProgress(pack.Id, "complete", pack.TotalSize, pack.TotalSize));
            return;
        }

        var temp = Path.Combine(DictionariesRoot, "." + pack.Id + ".download");
        if (Directory.Exists(temp)) Directory.Delete(temp, true);
        Directory.CreateDirectory(temp);
        var total = pack.TotalSize;
        long completed = 0;
        var lastReport = 0L;

        void Report(string stage, bool force = false)
        {
            var now = Environment.TickCount64;
            if (!force && now - lastReport < 70) return;
            lastReport = now;
            progress?.Report(new SpellDownloadProgress(pack.Id, stage, Math.Min(completed, total), total));
        }

        async Task FetchAsync(string url, string path, long expectedSize, string expectedSha)
        {
            using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using (var destination = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 65536, useAsync: true))
            {
                var buffer = new byte[81920];
                while (true)
                {
                    var read = await source.ReadAsync(buffer, cancellationToken);
                    if (read <= 0) break;
                    await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                    completed += read;
                    Report("download");
                }
                await destination.FlushAsync(cancellationToken);
            }
            Report("verify", force: true);
            VerifyFile(path, expectedSize, expectedSha, Path.GetFileName(path));
        }

        try
        {
            progress?.Report(new SpellDownloadProgress(pack.Id, "download", 0, total));
            await FetchAsync(pack.AffUrl, Path.Combine(temp, "index.aff"), pack.AffSize, pack.AffSha256);
            await FetchAsync(pack.DicUrl, Path.Combine(temp, "index.dic"), pack.DicSize, pack.DicSha256);
            await FetchAsync(pack.LicenseUrl, Path.Combine(temp, "license.txt"), pack.LicenseSize, pack.LicenseSha256);
            var meta = new DictionaryMeta
            {
                Id = pack.Id,
                Name = pack.Name,
                NativeName = pack.NativeName,
                Rtl = pack.Rtl,
                Script = pack.Script,
                License = pack.License,
                LicenseUrl = pack.LicenseUrl,
                Source = $"wooorm/dictionaries @ {SpellCheckCatalog.ManifestCommit[..12]}",
                Origin = "downloaded",
            };
            await File.WriteAllTextAsync(Path.Combine(temp, "meta.json"), JsonSerializer.Serialize(meta, MetaJson), new UTF8Encoding(false), cancellationToken);
            if (Directory.Exists(target)) Directory.Delete(target, true);
            Directory.Move(temp, target);
            progress?.Report(new SpellDownloadProgress(pack.Id, "complete", total, total));
        }
        catch
        {
            try { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            throw;
        }
    }

    /// <summary>Validates and imports a pair of Hunspell .aff/.dic files as a new user dictionary.</summary>
    public SpellImportResult Import(string affPath, string dicPath)
    {
        if (!File.Exists(affPath)) throw new FileNotFoundException("The .aff file was not found.", affPath);
        if (!File.Exists(dicPath)) throw new FileNotFoundException("The .dic file was not found.", dicPath);

        WordList words;
        try
        {
            words = WordList.CreateFromFiles(dicPath, affPath);
        }
        catch (Exception ex) when (ex is not IOException and not UnauthorizedAccessException)
        {
            throw new InvalidDataException("These files are not a valid Hunspell dictionary: " + ex.Message, ex);
        }
        if (words.RootCount == 0) throw new InvalidDataException("The dictionary contains no words.");

        var stem = DescribeStemSource(dicPath);
        var id = "import-" + SanitizeStem(stem);
        var script = SpellScripts.DetectFromWords(words.RootWords.Take(500)) ?? SpellScripts.FromCode(stem);
        if (script == SpellScript.Other) script = SpellScript.Latin;
        var description = DescribeStem(stem, script);
        var folder = Path.Combine(DictionariesRoot, id);
        var temp = Path.Combine(DictionariesRoot, "." + id + ".import");
        Directory.CreateDirectory(DictionariesRoot);
        if (Directory.Exists(temp)) Directory.Delete(temp, true);
        Directory.CreateDirectory(temp);
        try
        {
            File.Copy(affPath, Path.Combine(temp, "index.aff"), true);
            File.Copy(dicPath, Path.Combine(temp, "index.dic"), true);
            var meta = new DictionaryMeta
            {
                Id = id,
                Name = description.Name,
                NativeName = description.NativeName,
                Rtl = description.Rtl,
                Script = script,
                License = "Supplied with the imported files",
                LicenseUrl = "",
                Source = $"Imported from {Path.GetFileName(affPath)} / {Path.GetFileName(dicPath)}",
                Origin = "imported",
            };
            File.WriteAllText(Path.Combine(temp, "meta.json"), JsonSerializer.Serialize(meta, MetaJson), new UTF8Encoding(false));
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.Move(temp, folder);
        }
        catch
        {
            try { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            throw;
        }
        return new SpellImportResult(FromDisk(folder, id), words.RootCount);
    }

    /// <summary>
    /// Names an imported dictionary from the .dic file name. Packages often ship generic names such
    /// as <c>index.dic</c>, so the parent folder name is used next before falling back to a generic id.
    /// </summary>
    private static string DescribeStemSource(string dicPath)
    {
        static bool Generic(string? name) =>
            string.IsNullOrWhiteSpace(name) || name.ToLowerInvariant() is "index" or "dictionary" or "dict" or "words" or "main" or "default";

        var stem = Path.GetFileNameWithoutExtension(dicPath);
        if (!Generic(stem)) return stem;
        var parent = Path.GetFileName(Path.GetDirectoryName(Path.GetFullPath(dicPath)));
        if (!Generic(parent)) return parent!;
        return "dictionary";
    }

    private string UserFilePath(string languageId) => Path.Combine(UserRoot, SafeId(languageId) + ".txt");

    private static string SafeId(string? id)
    {
        var builder = new StringBuilder();
        foreach (var c in id ?? "")
        {
            if (char.IsLetterOrDigit(c) || c is '-' or '_') builder.Append(c);
            else if (builder.Length > 0 && builder[^1] != '-') builder.Append('-');
        }
        var result = builder.ToString().Trim('-');
        return result.Length == 0 ? "dictionary" : result;
    }

    private static string SanitizeStem(string stem)
    {
        var builder = new StringBuilder();
        foreach (var c in stem.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c)) builder.Append(c);
            else if (builder.Length > 0 && builder[^1] != '-') builder.Append('-');
        }
        var result = builder.ToString().Trim('-');
        return result.Length == 0 ? "dictionary" : result;
    }

    private static void VerifyFile(string path, long expectedSize, string expectedSha256, string label)
    {
        var actualSize = new FileInfo(path).Length;
        if (actualSize != expectedSize)
            throw new InvalidDataException($"The {label} file size did not match the manifest ({actualSize} instead of {expectedSize}).");
        using var stream = File.OpenRead(path);
        var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        if (!string.Equals(hash, expectedSha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"The {label} file failed its SHA-256 checksum check.");
    }

    private static (string Name, string NativeName, bool Rtl) DescribeStem(string stem, SpellScript script)
    {
        var code = stem.Replace('_', '-');
        try
        {
            var culture = CultureInfo.GetCultureInfo(code);
            var name = culture.EnglishName;
            if (!string.IsNullOrWhiteSpace(name) && !name.StartsWith("Unknown", StringComparison.OrdinalIgnoreCase))
            {
                var native = culture.NativeName;
                return (name, string.IsNullOrWhiteSpace(native) ? name : native, script is SpellScript.Arabic or SpellScript.Hebrew);
            }
        }
        catch (ArgumentException) { }
        return (stem, stem, script is SpellScript.Arabic or SpellScript.Hebrew);
    }

    private static SpellDictionaryInfo FromBundled(BundledDictionary bundled, string folder) => new()
    {
        Id = bundled.Id,
        Name = bundled.Name,
        NativeName = bundled.NativeName,
        Rtl = bundled.Rtl,
        Script = bundled.Script,
        License = bundled.License,
        LicenseUrl = "",
        Source = "Bundled with Adawat",
        Folder = folder,
        Bundled = true,
    };

    private static SpellDictionaryInfo FromBundledMissing(BundledDictionary bundled, string folder) => new()
    {
        Id = bundled.Id,
        Name = bundled.Name,
        NativeName = bundled.NativeName,
        Rtl = bundled.Rtl,
        Script = bundled.Script,
        License = bundled.License,
        LicenseUrl = "",
        Source = "Bundled (missing from this build)",
        Folder = folder,
        Bundled = true,
    };

    private static SpellDictionaryInfo FromPack(SpellPack pack, string folder) => new()
    {
        Id = pack.Id,
        Name = pack.Name,
        NativeName = pack.NativeName,
        Rtl = pack.Rtl,
        Script = pack.Script,
        License = pack.License,
        LicenseUrl = pack.LicenseUrl,
        Source = $"wooorm/dictionaries @ {SpellCheckCatalog.ManifestCommit[..12]}",
        Folder = folder,
        Downloaded = true,
    };

    private static SpellDictionaryInfo FromPackMissing(SpellPack pack, string folder) => new()
    {
        Id = pack.Id,
        Name = pack.Name,
        NativeName = pack.NativeName,
        Rtl = pack.Rtl,
        Script = pack.Script,
        License = pack.License,
        LicenseUrl = pack.LicenseUrl,
        Source = "Not installed",
        Folder = folder,
    };

    private static SpellDictionaryInfo FromDisk(string dir, string id)
    {
        DictionaryMeta? meta = null;
        var metaPath = Path.Combine(dir, "meta.json");
        if (File.Exists(metaPath))
        {
            try { meta = JsonSerializer.Deserialize<DictionaryMeta>(File.ReadAllText(metaPath, Encoding.UTF8), MetaJson); }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
        }
        var stem = id.StartsWith("import-", StringComparison.OrdinalIgnoreCase) ? id[7..] : id;
        var script = meta is { Script: not SpellScript.Other } ? meta.Script : SpellScripts.FromCode(stem);
        if (script == SpellScript.Other) script = SpellScript.Latin;
        var fallback = DescribeStem(stem, script);
        var name = string.IsNullOrWhiteSpace(meta?.Name) ? fallback.Name : meta.Name;
        var downloaded = string.Equals(meta?.Origin, "downloaded", StringComparison.OrdinalIgnoreCase);
        return new SpellDictionaryInfo
        {
            Id = id,
            Name = name,
            NativeName = string.IsNullOrWhiteSpace(meta?.NativeName) ? name : meta!.NativeName,
            Rtl = meta?.Rtl ?? fallback.Rtl,
            Script = script,
            License = string.IsNullOrWhiteSpace(meta?.License) ? "Supplied with the imported files" : meta!.License,
            LicenseUrl = meta?.LicenseUrl ?? "",
            Source = string.IsNullOrWhiteSpace(meta?.Source) ? "Imported" : meta!.Source,
            Folder = dir,
            Imported = !downloaded,
            Downloaded = downloaded,
        };
    }

    private sealed class DictionaryMeta
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string NativeName { get; set; } = "";
        public bool Rtl { get; set; }
        public SpellScript Script { get; set; }
        public string License { get; set; } = "";
        public string LicenseUrl { get; set; } = "";
        public string Source { get; set; } = "";
        public string Origin { get; set; } = "";
    }
}
