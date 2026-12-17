using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Adawat.Core.SpellCheck;

/// <summary>A word candidate in the source text, with its exact UTF-16 offset.</summary>
public readonly record struct SpellToken(int Index, int Length, string Word, SpellScript Script);

/// <summary>
/// Finds the words worth checking. URLs, e-mail addresses, file paths, inline/fenced code, numbers,
/// identifiers and camelCase tokens are skipped so only prose words reach the dictionaries.
/// </summary>
public static class SpellTokenizer
{
    private static readonly Regex SkipPattern = new(
        @"```[\s\S]*?```|~~~[\s\S]*?~~~|`[^`\r\n]*`" +
        @"|\b(?:[A-Za-z][A-Za-z0-9+.\-]{1,15}://|www\.)[^\s<>""'`]+" +
        @"|[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex CamelPattern = new(
        @"^(?:[a-z]+|[A-Z][a-z]+)(?:[A-Z]+[a-z]*)+$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static IReadOnlyList<SpellToken> Tokenize(string? text)
    {
        if (string.IsNullOrEmpty(text)) return [];
        var ranges = new List<(int Start, int End)>();
        foreach (Match match in SkipPattern.Matches(text))
            ranges.Add((match.Index, match.Index + match.Length));

        // A whitespace-delimited chunk is treated as code when it carries path separators, a sigil,
        // an underscore, an equals sign, a dotted name or digits mixed into a word.
        var pos = 0;
        while (pos < text.Length)
        {
            while (pos < text.Length && char.IsWhiteSpace(text[pos])) pos++;
            if (pos >= text.Length) break;
            var start = pos;
            while (pos < text.Length && !char.IsWhiteSpace(text[pos])) pos++;
            if (IsCodeChunk(text, start, pos)) ranges.Add((start, pos));
        }

        var merged = Merge(ranges);
        var tokens = new List<SpellToken>();
        var rangeCursor = 0;
        pos = 0;
        while (pos < text.Length)
        {
            while (rangeCursor < merged.Count && merged[rangeCursor].End <= pos) rangeCursor++;
            if (rangeCursor < merged.Count && merged[rangeCursor].Start <= pos && pos < merged[rangeCursor].End)
            {
                pos = merged[rangeCursor].End;
                continue;
            }

            var status = Rune.DecodeFromUtf16(text.AsSpan(pos), out var rune, out var consumed);
            if (status != OperationStatus.Done || consumed <= 0)
            {
                pos++;
                continue;
            }
            if (!Rune.IsLetter(rune))
            {
                pos += consumed;
                continue;
            }

            var start = pos;
            var letterCount = 0;
            var hasDigitOrUnderscore = false;
            while (pos < text.Length)
            {
                status = Rune.DecodeFromUtf16(text.AsSpan(pos), out rune, out consumed);
                if (status != OperationStatus.Done || consumed <= 0) break;
                if (Rune.IsLetter(rune))
                {
                    letterCount++;
                    pos += consumed;
                    continue;
                }
                if (IsMark(rune))
                {
                    pos += consumed;
                    continue;
                }
                if (Rune.IsDigit(rune))
                {
                    hasDigitOrUnderscore = true;
                    pos += consumed;
                    continue;
                }
                if (rune.Value is '_')
                {
                    hasDigitOrUnderscore = true;
                    pos += consumed;
                    continue;
                }
                if (rune.Value is 0x200C or 0x200D)
                {
                    if (pos > start) pos += consumed;
                    else break;
                    // Zero-width non-joiner / joiner belong inside Persian and Arabic words.
                    continue;
                }
                if (rune.Value is '\'' or 0x2019)
                {
                    if (pos > start && NextIsLetter(text, pos + consumed)) pos += consumed;
                    else break;
                    continue;
                }
                break;
            }

            var end = pos;
            if (end <= start) { pos = start + 1; continue; }
            while (rangeCursor < merged.Count && merged[rangeCursor].End <= start) rangeCursor++;
            if (rangeCursor < merged.Count && merged[rangeCursor].Start < end && merged[rangeCursor].End > start) continue;
            if (hasDigitOrUnderscore || letterCount < 2) continue;
            var word = text[start..end];
            if (CamelPattern.IsMatch(word)) continue;
            var script = SpellScripts.ScriptOf(word);
            if (script == SpellScript.Other) continue;
            tokens.Add(new SpellToken(start, end - start, word, script));
        }
        return tokens;
    }

    private static bool NextIsLetter(string text, int index)
    {
        if (index >= text.Length) return false;
        return Rune.DecodeFromUtf16(text.AsSpan(index), out var rune, out _) == OperationStatus.Done && Rune.IsLetter(rune);
    }

    private static bool IsMark(Rune rune)
    {
        var category = Rune.GetUnicodeCategory(rune);
        return category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;
    }

    private static bool IsAsciiWordChar(char c) => c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9');

    private static bool IsCodeChunk(string text, int start, int end)
    {
        bool hasLetter = false, hasDigit = false;
        var parenIndex = -1;
        for (var i = start; i < end; i++)
        {
            var c = text[i];
            switch (c)
            {
                case '/':
                case '\\':
                case '_':
                case '=':
                case '$':
                case '#':
                case '@':
                    return true;
                case '(' when parenIndex < 0:
                    parenIndex = i;
                    break;
            }
            if (char.IsLetter(c)) hasLetter = true;
            else if (char.IsDigit(c)) hasDigit = true;
        }
        if (hasDigit && hasLetter) return true;
        for (var i = start + 1; i + 1 < end; i++)
        {
            if (text[i] == '.' && IsAsciiWordChar(text[i - 1]) && IsAsciiWordChar(text[i + 1])) return true;
        }
        // A call such as print(value) or GetValue(x) is code, while (hello) stays prose.
        if (parenIndex > start)
        {
            var before = text[parenIndex - 1];
            var first = text[start];
            if ((char.IsLetterOrDigit(before) || before is '_' or ')') && (char.IsLetter(first) || first == '_')) return true;
        }
        return false;
    }

    private static List<(int Start, int End)> Merge(List<(int Start, int End)> ranges)
    {
        if (ranges.Count == 0) return ranges;
        ranges.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.End.CompareTo(b.End));
        var merged = new List<(int Start, int End)>(ranges.Count);
        foreach (var range in ranges)
        {
            if (range.End <= range.Start) continue;
            if (merged.Count > 0 && range.Start <= merged[^1].End)
                merged[^1] = (merged[^1].Start, Math.Max(merged[^1].End, range.End));
            else
                merged.Add(range);
        }
        return merged;
    }
}
