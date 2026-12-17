using System.Collections.Concurrent;
using WeCantSpell.Hunspell;

namespace Adawat.Core.SpellCheck;

/// <summary>One suspicious word in a checked text with its ranked suggestions (best first).</summary>
public sealed record SpellIssue(int Index, int Length, string Word, string LanguageId, IReadOnlyList<string> Suggestions);

/// <summary>The result of checking a text: the issues in reading order plus a few counters.</summary>
public sealed record SpellCheckSummary(string Text, IReadOnlyList<SpellIssue> Issues, int WordsChecked, int ActiveLanguages)
{
    public int IssueCount => Issues.Count;
}

/// <summary>
/// Checks text against the installed Hunspell dictionaries the user enabled. Words are only checked
/// against dictionaries of the same writing system; URLs, code, paths, numbers and e-mail addresses
/// are skipped by <see cref="SpellTokenizer"/>. Suggestions from all matching dictionaries are ranked
/// by edit distance and limited to five by default.
/// </summary>
public sealed class SpellCheckEngine
{
    private readonly SpellCheckStore _store;
    private readonly ConcurrentDictionary<string, Lazy<WordList>> _lists = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string[]> _suggestions = new(StringComparer.Ordinal);

    public SpellCheckEngine(SpellCheckStore? store = null) => _store = store ?? new SpellCheckStore();

    public SpellCheckStore Store => _store;

    public SpellCheckSummary Check(
        string text,
        IEnumerable<string>? enabledLanguages,
        IEnumerable<string>? ignoredWords = null,
        int maxSuggestions = 5,
        CancellationToken cancellationToken = default)
    {
        text ??= "";
        if (text.Length == 0) return new SpellCheckSummary(text, [], 0, 0);

        var installed = _store.Installed().ToDictionary(d => d.Id, StringComparer.OrdinalIgnoreCase);
        var resolved = new List<SpellDictionaryInfo>();
        var seenLanguages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (enabledLanguages != null)
        {
            foreach (var id in enabledLanguages)
            {
                if (string.IsNullOrWhiteSpace(id) || !seenLanguages.Add(id)) continue;
                if (installed.TryGetValue(id, out var info)) resolved.Add(info);
            }
        }
        if (resolved.Count == 0) return new SpellCheckSummary(text, [], 0, 0);

        var providers = new List<Provider>(resolved.Count);
        for (var i = 0; i < resolved.Count; i++)
        {
            var info = resolved[i];
            providers.Add(new Provider(info, LoadWordList(info), _store.ReadUserWords(info.Id), i));
        }

        var ignored = ignoredWords?
            .Where(word => !string.IsNullOrWhiteSpace(word))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var tokens = SpellTokenizer.Tokenize(text);
        var issues = new List<SpellIssue>();
        var checkedWords = 0;

        foreach (var token in tokens)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var matching = providers.Where(p => p.Info.Script == token.Script).ToList();
            if (matching.Count == 0) continue;
            checkedWords++;
            if (ignored != null && ignored.Contains(token.Word)) continue;

            var word = token.Word.Replace('’', '\'');
            var known = false;
            foreach (var provider in matching)
            {
                if (provider.User.Contains(word) || provider.User.Contains(token.Word) || provider.List.Check(word))
                {
                    known = true;
                    break;
                }
            }
            if (known) continue;

            var candidates = new List<(string Value, double Score)>();
            var seenSuggestions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var provider in matching)
            {
                var raw = RawSuggestions(provider.Info, provider.List, word);
                for (var rank = 0; rank < raw.Length; rank++)
                {
                    var value = raw[rank].Trim();
                    if (value.Length is 0 or > 64) continue;
                    if (string.Equals(value, token.Word, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!seenSuggestions.Add(value)) continue;
                    var script = SpellScripts.ScriptOf(value);
                    if (script != SpellScript.Other && script != token.Script) continue;
                    var distance = SpellText.EditDistance(word.ToLowerInvariant(), value.ToLowerInvariant());
                    candidates.Add((value, distance * 10 + rank * 0.6 + provider.Order * 0.5));
                }

                foreach (var userWord in provider.User)
                {
                    if (userWord.Length < 2 || string.Equals(userWord, token.Word, StringComparison.OrdinalIgnoreCase)) continue;
                    var userScript = SpellScripts.ScriptOf(userWord);
                    if (userScript != token.Script && userScript != SpellScript.Other) continue;
                    if (seenSuggestions.Contains(userWord)) continue;
                    var distance = SpellText.EditDistance(word.ToLowerInvariant(), userWord.ToLowerInvariant());
                    if (distance > 2) continue;
                    seenSuggestions.Add(userWord);
                    candidates.Add((userWord, distance * 10 + 6 + provider.Order * 0.5));
                }
            }

            var suggestions = candidates
                .OrderBy(candidate => candidate.Score)
                .ThenBy(candidate => candidate.Value.Length)
                .ThenBy(candidate => candidate.Value, StringComparer.OrdinalIgnoreCase)
                .Take(Math.Max(0, maxSuggestions))
                .Select(candidate => candidate.Value)
                .ToList();
            issues.Add(new SpellIssue(token.Index, token.Length, token.Word, matching[0].Info.Id, suggestions));
        }

        return new SpellCheckSummary(text, issues, checkedWords, providers.Count);
    }

    private WordList LoadWordList(SpellDictionaryInfo info)
    {
        var key = CacheKey(info);
        var lazy = _lists.GetOrAdd(key, _ => new Lazy<WordList>(() =>
        {
            try { return WordList.CreateFromFiles(info.DicPath, info.AffPath); }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                throw new InvalidDataException($"Couldn't load the {info.Name} dictionary: {ex.Message}", ex);
            }
        }, LazyThreadSafetyMode.ExecutionAndPublication));
        try { return lazy.Value; }
        catch
        {
            _lists.TryRemove(key, out _);
            throw;
        }
    }

    private string[] RawSuggestions(SpellDictionaryInfo info, WordList list, string word)
    {
        var key = CacheKey(info) + "\u0001" + word;
        return _suggestions.GetOrAdd(key, _ =>
        {
            try
            {
                return list.Suggest(word)
                    .Where(suggestion => !string.IsNullOrWhiteSpace(suggestion) && suggestion.IndexOfAny(['\r', '\n']) < 0)
                    .Take(16)
                    .ToArray();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return [];
            }
        });
    }

    private static string CacheKey(SpellDictionaryInfo info)
    {
        long affStamp = 0, dicStamp = 0;
        try { if (File.Exists(info.AffPath)) affStamp = File.GetLastWriteTimeUtc(info.AffPath).Ticks; }
        catch (IOException) { }
        try { if (File.Exists(info.DicPath)) dicStamp = File.GetLastWriteTimeUtc(info.DicPath).Ticks; }
        catch (IOException) { }
        return $"{info.Id}|{affStamp}|{dicStamp}";
    }

    private sealed record Provider(SpellDictionaryInfo Info, WordList List, HashSet<string> User, int Order);
}
