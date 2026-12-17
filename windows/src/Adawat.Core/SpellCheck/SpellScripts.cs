using System.Text;

namespace Adawat.Core.SpellCheck;

/// <summary>Maps letters to the writing system whose dictionary should check them.</summary>
public static class SpellScripts
{
    public static SpellScript Classify(Rune rune)
    {
        var v = rune.Value;
        if (v is (>= 0x0041 and <= 0x005A) or (>= 0x0061 and <= 0x007A) or (>= 0x00C0 and <= 0x024F)
            or (>= 0x1E00 and <= 0x1EFF) or (>= 0x2C60 and <= 0x2C7F) or (>= 0xA720 and <= 0xA7FF)
            or (>= 0xAB30 and <= 0xAB6F))
            return SpellScript.Latin;
        if (v is (>= 0x0600 and <= 0x06FF) or (>= 0x0750 and <= 0x077F) or (>= 0x08A0 and <= 0x08FF)
            or (>= 0xFB50 and <= 0xFDFF) or (>= 0xFE70 and <= 0xFEFF))
            return SpellScript.Arabic;
        if (v is (>= 0x0400 and <= 0x052F) or (>= 0x2DE0 and <= 0x2DFF) or (>= 0xA640 and <= 0xA69F))
            return SpellScript.Cyrillic;
        if (v is (>= 0x0370 and <= 0x03FF) or (>= 0x1F00 and <= 0x1FFF))
            return SpellScript.Greek;
        if (v is (>= 0x0590 and <= 0x05FF) or (>= 0xFB1D and <= 0xFB4F))
            return SpellScript.Hebrew;
        if (v is (>= 0x1100 and <= 0x11FF) or (>= 0x3130 and <= 0x318F) or (>= 0xAC00 and <= 0xD7AF))
            return SpellScript.Hangul;
        return SpellScript.Other;
    }

    /// <summary>The single script of the letters in <paramref name="text"/>, or Other when mixed, unknown or empty.</summary>
    public static SpellScript ScriptOf(string? text)
    {
        if (string.IsNullOrEmpty(text)) return SpellScript.Other;
        SpellScript? script = null;
        foreach (var rune in text.EnumerateRunes())
        {
            if (!Rune.IsLetter(rune)) continue;
            var found = Classify(rune);
            if (found == SpellScript.Other) return SpellScript.Other;
            if (script is null) script = found;
            else if (script != found) return SpellScript.Other;
        }
        return script ?? SpellScript.Other;
    }

    /// <summary>Picks the dominant script of a word list, used when importing a dictionary whose name says nothing.</summary>
    public static SpellScript? DetectFromWords(IEnumerable<string> words)
    {
        var counts = new Dictionary<SpellScript, int>();
        foreach (var word in words)
        {
            var script = ScriptOf(word);
            if (script == SpellScript.Other) continue;
            counts[script] = counts.TryGetValue(script, out var count) ? count + 1 : 1;
        }
        return counts.Count == 0 ? null : counts.OrderByDescending(pair => pair.Value).First().Key;
    }

    /// <summary>Best-effort script from a culture code such as <c>fr_FR</c> or a language id.</summary>
    public static SpellScript FromCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return SpellScript.Other;
        var prefix = code.Trim().Replace('_', '-');
        var dash = prefix.IndexOf('-');
        if (dash > 0) prefix = prefix[..dash];
        return prefix.ToLowerInvariant() switch
        {
            "ar" or "fa" or "ur" or "ps" or "sd" or "ug" or "ku" => SpellScript.Arabic,
            "he" or "iw" or "yi" => SpellScript.Hebrew,
            "ru" or "uk" or "be" or "bg" or "sr" or "mk" or "kk" or "ky" or "tg" or "mn" => SpellScript.Cyrillic,
            "el" => SpellScript.Greek,
            "ko" => SpellScript.Hangul,
            "en" or "fr" or "de" or "es" or "it" or "pt" or "nl" or "pl" or "sv" or "da" or "nb" or "nn" or "no"
                or "cs" or "sk" or "hu" or "ro" or "tr" or "vi" or "fi" or "et" or "lv" or "lt" or "hr" or "sl"
                or "ca" or "gl" or "eu" or "id" or "ms" or "af" or "sw" or "az" or "uz" or "sq" or "is" or "ga"
                or "cy" or "mt" or "tl" or "la" => SpellScript.Latin,
            _ => SpellScript.Other,
        };
    }
}
