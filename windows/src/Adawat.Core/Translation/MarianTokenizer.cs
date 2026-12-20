using System.Text;
using System.Text.Json;

namespace Adawat.Core.Translation;

/// <summary>
/// A small, dependency-free implementation of the SentencePiece Unigram tokenizer stored in the
/// tokenizer.json that ships with each Marian/OPUS-MT language pack. It handles the exact setup
/// Hugging Face's MarianTokenizer exports: identity normalization, whitespace split, ▁ metaspace
/// prefix, Viterbi unigram segmentation, and the trailing &lt;/s&gt; token.
/// </summary>
public sealed class MarianTokenizer
{
    private sealed class TrieNode
    {
        public Dictionary<char, TrieNode>? Children;
        public int Id = -1;
        public double Score;
    }

    private readonly TrieNode _root = new();
    private readonly string[] _idToPiece;
    private readonly Dictionary<string, int> _specialByContent = new(StringComparer.Ordinal);
    private readonly HashSet<int> _specialIds = [];
    private readonly int _unkId;
    private readonly double _unkScore;
    private readonly double _minScore = double.PositiveInfinity;

    public int EosId { get; }
    public int UnkId => _unkId;
    public int PadId { get; }
    public int VocabSize => _idToPiece.Length;

    public MarianTokenizer(string tokenizerJsonPath)
    {
        var text = File.ReadAllText(tokenizerJsonPath);
        using var doc = JsonDocument.Parse(text);
        var root = doc.RootElement;

        var maxId = 0;
        if (root.TryGetProperty("added_tokens", out var added) && added.ValueKind == JsonValueKind.Array)
        {
            foreach (var token in added.EnumerateArray())
            {
                if (!token.TryGetProperty("id", out var idProp) || !token.TryGetProperty("content", out var contentProp)) continue;
                var id = idProp.GetInt32();
                var content = contentProp.GetString() ?? "";
                if (id > maxId) maxId = id;
                _specialByContent[content] = id;
                _specialIds.Add(id);
            }
        }

        var model = root.GetProperty("model");
        var unkId = model.TryGetProperty("unk_id", out var unkProp) ? unkProp.GetInt32() : 1;
        var vocab = model.GetProperty("vocab");
        var pieces = new List<(string Piece, int Id, double Score)>(vocab.GetArrayLength());
        var index = 0;
        foreach (var entry in vocab.EnumerateArray())
        {
            var piece = entry[0].GetString() ?? "";
            var score = entry[1].GetDouble();
            if (index > maxId) maxId = index;
            pieces.Add((piece, index, score));
            if (score > -99.5 && score < _minScore) _minScore = score;
            index++;
        }
        if (double.IsPositiveInfinity(_minScore)) _minScore = -10;
        _unkScore = _minScore - 10.0;
        _unkId = unkId;

        _idToPiece = new string[maxId + 1];
        for (var i = 0; i < _idToPiece.Length; i++) _idToPiece[i] = "";
        for (var i = 0; i < pieces.Count; i++)
        {
            var (piece, id, score) = pieces[i];
            _idToPiece[id] = piece;
            if (_specialIds.Contains(id) || score <= -99.5) continue;
            Insert(piece, id, score);
        }
        foreach (var token in root.GetProperty("added_tokens").EnumerateArray())
        {
            var id = token.GetProperty("id").GetInt32();
            var content = token.GetProperty("content").GetString() ?? "";
            if (id < _idToPiece.Length && string.IsNullOrEmpty(_idToPiece[id])) _idToPiece[id] = content;
        }

        EosId = _specialByContent.TryGetValue("</s>", out var eos) ? eos : 0;
        PadId = _specialByContent.TryGetValue("<pad>", out var pad) ? pad : EosId;
    }

    private void Insert(string piece, int id, double score)
    {
        if (piece.Length == 0) return;
        var node = _root;
        foreach (var ch in piece)
        {
            node.Children ??= new Dictionary<char, TrieNode>();
            if (!node.Children.TryGetValue(ch, out var next))
            {
                next = new TrieNode();
                node.Children[ch] = next;
            }
            node = next;
        }
        // Prefer the lowest id if the same surface appears twice.
        if (node.Id < 0 || id < node.Id)
        {
            node.Id = id;
            node.Score = score;
        }
    }

    /// <summary>Finds the id of an exact vocabulary piece (used for sentence-initial target language tokens).</summary>
    public int FindTokenId(string piece)
    {
        if (string.IsNullOrEmpty(piece)) return -1;
        for (var id = 0; id < _idToPiece.Length; id++)
            if (string.Equals(_idToPiece[id], piece, StringComparison.Ordinal)) return id;
        return -1;
    }

    /// <summary>Encodes text to token ids including the trailing end-of-sequence token.</summary>
    public int[] Encode(string text, bool addEos = true)
    {
        var ids = new List<int>(Math.Max(8, text.Length / 3));
        foreach (var word in SplitWords(text))
        {
            if (_specialByContent.TryGetValue(word, out var special))
            {
                ids.Add(special);
                continue;
            }
            var marked = word.StartsWith('▁') ? word : "▁" + word;
            Segment(marked, ids);
        }
        if (addEos) ids.Add(EosId);
        return ids.ToArray();
    }

    private static IEnumerable<string> SplitWords(string text)
    {
        var start = -1;
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                if (start >= 0)
                {
                    yield return text[start..i];
                    start = -1;
                }
            }
            else if (start < 0) start = i;
        }
        if (start >= 0) yield return text[start..];
    }

    private void Segment(string word, List<int> output)
    {
        var n = word.Length;
        if (n == 0) return;
        var best = new double[n + 1];
        var prev = new int[n + 1];
        var prevId = new int[n + 1];
        Array.Fill(best, double.NegativeInfinity);
        best[0] = 0;
        prev[0] = -1;

        for (var i = 0; i < n; i++)
        {
            if (double.IsNegativeInfinity(best[i])) continue;
            // Unknown single character fallback.
            var unkScore = best[i] + _unkScore;
            if (unkScore > best[i + 1])
            {
                best[i + 1] = unkScore;
                prev[i + 1] = i;
                prevId[i + 1] = _unkId;
            }
            if (_root.Children == null || !_root.Children.TryGetValue(word[i], out var node)) continue;
            for (var j = i; j < n; j++)
            {
                if (node == null) break;
                if (node.Id >= 0)
                {
                    var candidate = best[i] + node.Score;
                    if (candidate > best[j + 1])
                    {
                        best[j + 1] = candidate;
                        prev[j + 1] = i;
                        prevId[j + 1] = node.Id;
                    }
                }
                if (j + 1 < n && node.Children != null)
                    node.Children.TryGetValue(word[j + 1], out node);
                else
                    node = null;
            }
        }

        var reversed = new List<int>();
        for (var pos = n; pos > 0; pos = prev[pos])
        {
            if (prevId[pos] >= 0) reversed.Add(prevId[pos]);
            if (prev[pos] < 0) break;
        }
        for (var k = reversed.Count - 1; k >= 0; k--) output.Add(reversed[k]);
    }

    /// <summary>Decodes generated token ids back to readable target text.</summary>
    public string Decode(IEnumerable<int> ids)
    {
        var sb = new StringBuilder();
        foreach (var id in ids)
        {
            if (id < 0 || id >= _idToPiece.Length) continue;
            if (_specialIds.Contains(id)) continue;
            var piece = _idToPiece[id];
            if (string.IsNullOrEmpty(piece) || piece is "</s>" or "<pad>" or "<unk>") continue;
            sb.Append(piece);
        }
        var text = sb.ToString().Replace('▁', ' ').Trim();
        text = text.Replace(" .", ".").Replace(" ,", ",").Replace(" ?", "?").Replace(" !", "!")
            .Replace(" ;", ";").Replace(" :", ":").Replace(" ،", "،").Replace(" ؟", "؟")
            .Replace(" !", "!").Replace("« ", "«").Replace(" »", "»");
        return text;
    }
}
