namespace Adawat.Core.SpellCheck;

/// <summary>The writing systems the spell-check dictionaries cover.</summary>
public enum SpellScript { Latin, Arabic, Cyrillic, Greek, Hebrew, Hangul, Other }

/// <summary>A dictionary that ships inside the app and works without a download.</summary>
public sealed record BundledDictionary(string Id, string Name, string NativeName, bool Rtl, SpellScript Script, string License)
{
    public string DisplayName => string.Equals(Name, NativeName, StringComparison.Ordinal) ? Name : $"{Name} · {NativeName}";
}

/// <summary>One downloadable dictionary in the pinned manifest. Every file is verified by size and SHA-256.</summary>
public sealed record SpellPack(
    string Id, string RepoDir, string Name, string NativeName, bool Rtl, SpellScript Script, string License,
    long AffSize, string AffSha256, long DicSize, string DicSha256, long LicenseSize, string LicenseSha256)
{
    public long TotalSize => AffSize + DicSize + LicenseSize;
    public string AffUrl => $"{SpellCheckCatalog.RawBase}/{RepoDir}/index.aff";
    public string DicUrl => $"{SpellCheckCatalog.RawBase}/{RepoDir}/index.dic";
    public string LicenseUrl => $"{SpellCheckCatalog.RawBase}/{RepoDir}/license";
    public string DisplayName => string.Equals(Name, NativeName, StringComparison.Ordinal) ? Name : $"{Name} · {NativeName}";
}

/// <summary>The built-in dictionary catalog: bundled Arabic and English plus download packs from a pinned commit.</summary>
public static class SpellCheckCatalog
{
    /// <summary>Fixed wooorm/dictionaries commit so every URL, size and hash stays reproducible.</summary>
    public const string ManifestCommit = "8cfea406b505e4d7df52d5a19bce525df98c54ab";
    public const string RawBase = "https://raw.githubusercontent.com/wooorm/dictionaries/" + ManifestCommit + "/dictionaries";

    public static IReadOnlyList<BundledDictionary> Bundled => SpellDictionaryData.Bundled;
    public static IReadOnlyList<SpellPack> Downloadable => SpellDictionaryData.Packs;

    public static BundledDictionary? FindBundled(string? id) =>
        string.IsNullOrWhiteSpace(id) ? null : Bundled.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));

    public static SpellPack? FindPack(string? id) =>
        string.IsNullOrWhiteSpace(id) ? null : Downloadable.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));
}
