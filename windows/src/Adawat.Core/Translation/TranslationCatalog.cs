using System.Globalization;

namespace Adawat.Core.Translation;

/// <summary>A language the offline packs cover.</summary>
public sealed record TranslationLanguage(string Code, string Name, bool Rtl);

/// <summary>One downloadable file of a language pack.</summary>
public sealed record TranslationPackFile(string Name, string Url, long Size, string Sha256 = "", string BlobSha1 = "");

/// <summary>One direction (source → target) of an offline OPUS-MT model.</summary>
public sealed record TranslationPack(string Id, string Source, string Target, ulong SizeBytes, IReadOnlyList<TranslationPackFile> Files, string? TargetLanguageToken = null)
{
    public string Title => $"{TranslationCatalog.Name(Source)} → {TranslationCatalog.Name(Target)}";
    public string ShortTitle => $"{TranslationCatalog.Name(Source)} to {TranslationCatalog.Name(Target)}";
    public string License => Id is "en-de" or "ru-en" ? "CC-BY-4.0" : "Apache-2.0";
    public string Attribution => "Helsinki-NLP OPUS-MT, int8 ONNX export by Xenova";
    public long Bytes => (long)Math.Min(SizeBytes, long.MaxValue);
}

/// <summary>The built-in list of languages and downloadable offline language packs.</summary>
public static class TranslationCatalog
{
    public static IReadOnlyList<TranslationPack> Packs => TranslationPackData.Packs;

    /// <summary>Every language that appears in the pack manifest, in manifest order.</summary>
    public static IReadOnlyList<TranslationLanguage> Languages { get; } = BuildLanguages();

    /// <summary>Languages that can be chosen as the source, derived from the manifest.</summary>
    public static IReadOnlyList<TranslationLanguage> SourceLanguages { get; } = Languages
        .Where(language => Packs.Any(pack => pack.Source == language.Code))
        .ToList();

    private static IReadOnlyList<TranslationLanguage> BuildLanguages()
    {
        var codes = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pack in TranslationPackData.Packs)
        {
            foreach (var code in new[] { pack.Source, pack.Target })
            {
                var normalized = Normalize(code);
                if (normalized.Length == 0 || !seen.Add(normalized)) continue;
                codes.Add(normalized);
            }
        }
        return codes.Select(Describe).ToList();
    }

    private static TranslationLanguage Describe(string code)
    {
        try
        {
            var culture = CultureInfo.GetCultureInfo(code);
            var name = culture.EnglishName;
            if (!string.IsNullOrWhiteSpace(name) && !name.StartsWith("Unknown", StringComparison.OrdinalIgnoreCase))
                return new TranslationLanguage(code, name, culture.TextInfo.IsRightToLeft);
        }
        catch (ArgumentException)
        {
        }
        return new TranslationLanguage(code, code.ToUpperInvariant(), false);
    }

    public static string Normalize(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return "";
        var trimmed = code.Trim().ToLowerInvariant();
        var dash = trimmed.IndexOfAny(['-', '_']);
        return dash > 0 ? trimmed[..dash] : trimmed;
    }

    public static TranslationLanguage? Language(string? code)
    {
        var normalized = Normalize(code);
        return Languages.FirstOrDefault(l => l.Code == normalized);
    }

    public static string Name(string? code) => Language(code)?.Name ?? (string.IsNullOrWhiteSpace(code) ? "?" : code!);

    public static bool IsRtl(string? code) => Language(code)?.Rtl ?? false;

    public static TranslationPack? Find(string? source, string? target)
    {
        var s = Normalize(source);
        var t = Normalize(target);
        return Packs.FirstOrDefault(p => p.Source == s && p.Target == t);
    }

    public static TranslationPack? ById(string id) => Packs.FirstOrDefault(p => p.Id == id);

    public static string PairId(string? source, string? target) => $"{Normalize(source)}-{Normalize(target)}";

    /// <summary>Target languages that have a direct pack from <paramref name="source"/>, derived from the manifest.</summary>
    public static IReadOnlyList<TranslationLanguage> TargetLanguages(string? source)
    {
        var s = Normalize(source);
        var targets = Packs.Where(p => p.Source == s).Select(p => Normalize(p.Target)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Languages.Where(l => targets.Contains(l.Code)).ToList();
    }

    /// <summary>
    /// Keeps a stored pair valid against the manifest: falls back to English when the source is unknown
    /// and to Arabic (for English) or the first available target when the direction does not exist.
    /// </summary>
    public static (string Source, string Target) NormalizePair(string? source, string? target)
    {
        var s = Normalize(source);
        if (s.Length == 0 || !Packs.Any(pack => pack.Source == s))
            s = Packs.Any(pack => pack.Source == "en") ? "en" : Packs[0].Source;
        var candidates = Packs.Where(pack => pack.Source == s).Select(pack => Normalize(pack.Target)).ToList();
        var t = Normalize(target);
        if (t.Length == 0 || !candidates.Contains(t, StringComparer.OrdinalIgnoreCase))
            t = s != "ar" && candidates.Contains("ar", StringComparer.OrdinalIgnoreCase)
                ? "ar"
                : candidates.FirstOrDefault() ?? "";
        return (s, t);
    }

    public static bool CanSwap(string? source, string? target) => Find(target, source) is not null;

    public static IReadOnlyList<TranslationLanguage> LanguagesFor(string? code, bool asTarget)
    {
        var normalized = Normalize(code);
        var related = Packs.Where(p => asTarget ? p.Source == normalized : p.Target == normalized)
            .Select(p => asTarget ? p.Target : p.Source)
            .ToHashSet();
        var list = Languages.Where(l => related.Contains(l.Code)).ToList();
        return list.Count > 0 ? list : Languages;
    }
}
