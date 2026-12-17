using System.Text;

namespace Adawat.Core.SpellCheck;

/// <summary>Text helpers that apply corrections while keeping spacing, punctuation, line breaks and case.</summary>
public static class SpellText
{
    /// <summary>Gives a replacement the capitalisation of the word it replaces.</summary>
    public static string ApplyCase(string original, string replacement)
    {
        if (string.IsNullOrEmpty(original) || string.IsNullOrEmpty(replacement)) return replacement;
        bool hasUpper = false, hasLower = false;
        foreach (var c in original)
        {
            if (char.IsUpper(c)) hasUpper = true;
            else if (char.IsLower(c)) hasLower = true;
        }
        if (!hasUpper) return replacement;
        if (!hasLower) return replacement.ToUpperInvariant();
        if (char.IsUpper(original[0]))
        {
            var chars = replacement.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                if (!char.IsLetter(chars[i])) continue;
                chars[i] = char.ToUpperInvariant(chars[i]);
                break;
            }
            return new string(chars);
        }
        return replacement;
    }

    /// <summary>Replaces one word at its exact offset, leaving everything around it unchanged.</summary>
    public static string ReplaceAt(string text, int index, int length, string originalWord, string replacement)
    {
        if (index < 0 || length < 0 || index + length > text.Length)
            throw new ArgumentOutOfRangeException(nameof(index));
        var cased = ApplyCase(originalWord, replacement);
        return string.Concat(text.AsSpan(0, index), cased.AsSpan(), text.AsSpan(index + length));
    }

    /// <summary>Replaces every prose occurrence of a word (same spelling ignoring case) with a correction.</summary>
    public static string ReplaceAll(string text, string word, string replacement, bool ignoreCase = true)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(word) || string.IsNullOrEmpty(replacement)) return text;
        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var tokens = SpellTokenizer.Tokenize(text);
        var builder = new StringBuilder(text.Length + 16);
        var position = 0;
        foreach (var token in tokens)
        {
            if (!string.Equals(token.Word, word, comparison)) continue;
            builder.Append(text, position, token.Index - position);
            builder.Append(ApplyCase(token.Word, replacement));
            position = token.Index + token.Length;
        }
        if (position == 0) return text;
        builder.Append(text, position, text.Length - position);
        return builder.ToString();
    }

    /// <summary>Optimal-string-alignment edit distance: typo transpositions count as one change.</summary>
    public static int EditDistance(string a, string b)
    {
        if (a == b) return 0;
        if (a.Length == 0) return b.Length;
        if (b.Length == 0) return a.Length;
        var distance = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) distance[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) distance[0, j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                var value = Math.Min(Math.Min(distance[i - 1, j] + 1, distance[i, j - 1] + 1), distance[i - 1, j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    value = Math.Min(value, distance[i - 2, j - 2] + 1);
                distance[i, j] = value;
            }
        }
        return distance[a.Length, b.Length];
    }
}
