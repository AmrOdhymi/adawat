using System.Text.Json;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace Adawat.Core.Translation;

/// <summary>
/// Runs the downloadable OPUS-MT (Marian) models exported to int8 ONNX. The encoder reads the
/// source tokens; the merged decoder generates one target token at a time while keeping its key
/// and value caches. Nothing here touches the network: a pack must already be installed.
/// </summary>
public sealed class OfflineTranslationProvider : ITranslationProvider, IDisposable
{
    private sealed class Model : IDisposable
    {
        public int Refs { get; set; }
        public long LastUsed { get; set; }
        public bool Retired { get; set; }
        private bool _disposed;

        public required InferenceSession Encoder { get; init; }
        public required InferenceSession Decoder { get; init; }
        public required MarianTokenizer Tokenizer { get; init; }
        public required string EncoderInputIds { get; init; }
        public required string EncoderAttentionMask { get; init; }
        public required string EncoderOutput { get; init; }
        public required string DecoderInputIds { get; init; }
        public required string DecoderEncoderMask { get; init; }
        public required string DecoderEncoderStates { get; init; }
        public required string DecoderLogits { get; init; }
        public required string UseCacheBranch { get; init; }
        public required int StartTokenId { get; init; }
        public required int EosTokenId { get; init; }
        public required int PrefixTokenId { get; init; }
        public required int Heads { get; init; }
        public required int HeadDim { get; init; }
        public required int Layers { get; init; }
        public required SemaphoreSlim Gate { get; init; }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { Encoder.Dispose(); } catch { }
            try { Decoder.Dispose(); } catch { }
            try { Gate.Dispose(); } catch { }
        }
    }

    private const int MaxSourceTokens = 384;
    private const int MaxNewTokens = 400;
    private const int MaxCachedModels = 2;

    private readonly TranslationPackStore _packs;
    private readonly Dictionary<string, Model> _models = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<Model> _retired = [];
    private readonly object _gate = new();
    private long _clock;
    private bool _disposed;

    public OfflineTranslationProvider(TranslationPackStore packs) => _packs = packs;

    public string Id => "opus-mt-onnx";

    public bool IsAvailable(string source, string target) => _packs.IsInstalled(source, target);

    public async Task<string> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken)
    {
        if (_disposed) throw new TranslationException("The translation engine has been closed.");
        var pack = TranslationCatalog.Find(request.Source, request.Target)
            ?? throw new TranslationException($"No offline language pack exists for {TranslationCatalog.Name(request.Source)} → {TranslationCatalog.Name(request.Target)}.");
        if (!_packs.IsInstalled(pack.Id)) throw new TranslationPackMissingException(pack.Source, pack.Target);
        if (string.IsNullOrWhiteSpace(request.Text)) return "";

        var model = await Task.Run(() => Acquire(pack), cancellationToken).ConfigureAwait(false);
        try
        {
            await model.Gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                return await Task.Run(() => TranslateCore(model, request.Text, cancellationToken), cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                model.Gate.Release();
            }
        }
        finally
        {
            Release(model);
        }
    }

    public Task WarmupAsync(string source, string target, CancellationToken cancellationToken = default)
    {
        if (_disposed) return Task.CompletedTask;
        var pack = TranslationCatalog.Find(source, target);
        if (pack == null || !_packs.IsInstalled(pack.Id)) return Task.CompletedTask;
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                Release(Acquire(pack));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Warmup is best effort; the real translation reports a broken pack to the user.
            }
        }, cancellationToken);
    }

    /// <summary>Returns a model with one reference held; the caller must call <see cref="Release"/> in finally.</summary>
    private Model Acquire(TranslationPack pack)
    {
        lock (_gate)
        {
            if (_disposed) throw new TranslationException("The translation engine has been closed.");
            if (_models.TryGetValue(pack.Id, out var existing))
            {
                existing.Refs++;
                existing.LastUsed = ++_clock;
                return existing;
            }
            var folder = _packs.PackFolder(pack.Id);
            var configPath = Path.Combine(folder, "config.json");
            var tokenizerPath = Path.Combine(folder, "tokenizer.json");
            var encoderPath = Path.Combine(folder, "encoder_model_int8.onnx");
            var decoderPath = Path.Combine(folder, "decoder_model_merged_int8.onnx");
            foreach (var path in new[] { configPath, tokenizerPath, encoderPath, decoderPath })
            {
                if (!File.Exists(path))
                    throw new TranslationException($"The {pack.Title} language pack is incomplete. Delete it and download it again.");
            }

            try
            {
                using var configDoc = JsonDocument.Parse(File.ReadAllText(configPath));
                var config = configDoc.RootElement;
                var tokenizer = new MarianTokenizer(tokenizerPath);
                var prefixTokenId = -1;
                if (!string.IsNullOrWhiteSpace(pack.TargetLanguageToken))
                {
                    prefixTokenId = tokenizer.FindTokenId(pack.TargetLanguageToken);
                    if (prefixTokenId < 0)
                        throw new TranslationException($"The {pack.Title} language pack is missing the {pack.TargetLanguageToken} token. Delete it and download it again.");
                }
                var start = config.TryGetProperty("decoder_start_token_id", out var startProp) ? startProp.GetInt32() : tokenizer.PadId;
                var eos = config.TryGetProperty("eos_token_id", out var eosProp) ? eosProp.GetInt32() : tokenizer.EosId;
                var heads = config.TryGetProperty("decoder_attention_heads", out var headsProp) ? headsProp.GetInt32() : 8;
                var dModel = config.TryGetProperty("d_model", out var dModelProp) ? dModelProp.GetInt32() : 512;
                var layers = config.TryGetProperty("decoder_layers", out var layersProp) ? layersProp.GetInt32() : 6;

                var options = new SessionOptions
                {
                    GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
                    ExecutionMode = ExecutionMode.ORT_SEQUENTIAL,
                    IntraOpNumThreads = Math.Clamp(Environment.ProcessorCount - 1, 1, 8),
                    InterOpNumThreads = 1,
                };
                InferenceSession? encoder = null;
                InferenceSession? decoder = null;
                SemaphoreSlim? gate = null;
                var added = false;
                try
                {
                    encoder = new InferenceSession(encoderPath, options);
                    decoder = new InferenceSession(decoderPath, options);

                    var encIn = encoder.InputMetadata.Keys.ToList();
                    var encOut = encoder.OutputMetadata.Keys.ToList();
                    var decIn = decoder.InputMetadata.Keys.ToList();
                    var decOut = decoder.OutputMetadata.Keys.ToList();

                    string Pick(IReadOnlyList<string> names, params string[] candidates) =>
                        candidates.FirstOrDefault(names.Contains) ?? candidates[0];

                    gate = new SemaphoreSlim(1, 1);
                    var model = new Model
                    {
                        Refs = 1,
                        LastUsed = ++_clock,
                        Encoder = encoder,
                        Decoder = decoder,
                        Tokenizer = tokenizer,
                        EncoderInputIds = Pick(encIn, "input_ids"),
                        EncoderAttentionMask = Pick(encIn, "attention_mask"),
                        EncoderOutput = Pick(encOut, "last_hidden_state", "encoder_hidden_states"),
                        DecoderInputIds = Pick(decIn, "input_ids"),
                        DecoderEncoderMask = Pick(decIn, "encoder_attention_mask"),
                        DecoderEncoderStates = Pick(decIn, "encoder_hidden_states"),
                        DecoderLogits = Pick(decOut, "logits"),
                        UseCacheBranch = Pick(decIn, "use_cache_branch"),
                        StartTokenId = start,
                        EosTokenId = eos,
                        PrefixTokenId = prefixTokenId,
                        Heads = Math.Max(1, heads),
                        HeadDim = Math.Max(1, dModel / Math.Max(1, heads)),
                        Layers = Math.Max(1, layers),
                        Gate = gate,
                    };

                    // Sanity check the merged decoder: every layer needs both cache pairs.
                    for (var layer = 0; layer < model.Layers; layer++)
                    {
                        if (!decIn.Contains($"past_key_values.{layer}.decoder.key") ||
                            !decIn.Contains($"past_key_values.{layer}.encoder.key") ||
                            !decOut.Contains($"present.{layer}.decoder.key") ||
                            !decOut.Contains($"present.{layer}.encoder.key"))
                        {
                            throw new TranslationException("This language pack uses an unsupported model layout. Delete it and download it again.");
                        }
                    }

                    _models[pack.Id] = model;
                    added = true;
                    TrimLocked();
                    return model;
                }
                finally
                {
                    options.Dispose();
                    if (!added)
                    {
                        try { gate?.Dispose(); } catch { }
                        try { decoder?.Dispose(); } catch { }
                        try { encoder?.Dispose(); } catch { }
                    }
                }
            }
            catch (TranslationException) { throw; }
            catch (Exception ex)
            {
                throw new TranslationException($"Could not open the {pack.Title} language pack: {ex.Message}", ex);
            }
        }
    }

    private void Release(Model model)
    {
        lock (_gate)
        {
            model.Refs--;
            if (model.Refs > 0) return;
            if (model.Retired)
            {
                if (_retired.Remove(model)) model.Dispose();
                return;
            }
            TrimLocked();
        }
    }

    /// <summary>Drops least-recently-used idle models while the cache is over its limit. Caller holds _gate.</summary>
    private void TrimLocked()
    {
        while (_models.Count > MaxCachedModels)
        {
            string? oldestKey = null;
            Model? oldest = null;
            foreach (var (key, candidate) in _models)
            {
                if (candidate.Refs != 0) continue;
                if (oldest is null || candidate.LastUsed < oldest.LastUsed)
                {
                    oldestKey = key;
                    oldest = candidate;
                }
            }
            if (oldestKey is null) return;
            _models.Remove(oldestKey);
            oldest!.Dispose();
        }
    }

    private static string TranslateCore(Model model, string text, CancellationToken cancellationToken)
    {
        var tokenizer = model.Tokenizer;
        var outputLines = new List<string>();
        foreach (var rawLine in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(rawLine))
            {
                outputLines.Add("");
                continue;
            }

            var pieces = new List<string>();
            var reservedTokens = 1 + (model.PrefixTokenId >= 0 ? 1 : 0);
            foreach (var chunk in ChunkLine(tokenizer, rawLine, reservedTokens))
            {
                cancellationToken.ThrowIfCancellationRequested();
                pieces.Add(Generate(model, chunk, cancellationToken));
            }
            outputLines.Add(string.Join(" ", pieces.Where(p => !string.IsNullOrWhiteSpace(p))));
        }
        return string.Join(Environment.NewLine, outputLines).Trim();
    }

    /// <summary>Splits a long line into chunks that fit the model's source limit, at word boundaries.</summary>
    private static IEnumerable<string> ChunkLine(MarianTokenizer tokenizer, string line, int reservedTokens)
    {
        if (tokenizer.Encode(line, addEos: false).Length + reservedTokens <= MaxSourceTokens)
        {
            yield return line;
            yield break;
        }

        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var current = new List<string>();
        foreach (var word in words)
        {
            current.Add(word);
            if (tokenizer.Encode(string.Join(' ', current), addEos: false).Length + reservedTokens <= MaxSourceTokens) continue;
            if (current.Count > 1)
            {
                current.RemoveAt(current.Count - 1);
                yield return string.Join(' ', current);
                current.Clear();
                current.Add(word);
            }
            else
            {
                yield return string.Join(' ', current);
                current.Clear();
            }
        }
        if (current.Count > 0) yield return string.Join(' ', current);
    }

    private static string Generate(Model model, string source, CancellationToken cancellationToken)
    {
        var sourceIds = model.Tokenizer.Encode(source);
        if (sourceIds.Length == 0) return "";
        if (model.PrefixTokenId >= 0)
        {
            var prefixed = new int[sourceIds.Length + 1];
            prefixed[0] = model.PrefixTokenId;
            sourceIds.CopyTo(prefixed, 1);
            sourceIds = prefixed;
        }
        if (sourceIds.Length > MaxSourceTokens)
            sourceIds = sourceIds[..MaxSourceTokens];

        var batch = 1;
        var sourceLength = sourceIds.Length;
        var ids = new DenseTensor<long>(sourceIds.Select(id => (long)id).ToArray(), new[] { batch, sourceLength });
        var mask = new DenseTensor<long>(Enumerable.Repeat(1L, sourceLength).ToArray(), new[] { batch, sourceLength });

        float[] hidden;
        using (var encoderResults = model.Encoder.Run(
            [
                NamedOnnxValue.CreateFromTensor(model.EncoderInputIds, ids),
                NamedOnnxValue.CreateFromTensor(model.EncoderAttentionMask, mask),
            ]))
        {
            var output = encoderResults.First(result => result.Name == model.EncoderOutput).AsTensor<float>();
            hidden = output.ToArray();
        }
        var hiddenDims = new[] { batch, sourceLength, hidden.Length / Math.Max(1, batch * sourceLength) };
        var encoderStates = new DenseTensor<float>(hidden, hiddenDims);

        var past = new Dictionary<string, DenseTensor<float>>(StringComparer.Ordinal);
        for (var layer = 0; layer < model.Layers; layer++)
        {
            foreach (var side in new[] { "decoder", "encoder" })
            {
                foreach (var kind in new[] { "key", "value" })
                {
                    // The merged decoder's Reshape nodes reject a zero-length cache, so the first
                    // (no-cache) pass receives a one-step zero cache that it ignores.
                    past[$"past_key_values.{layer}.{side}.{kind}"] = new DenseTensor<float>(
                        new float[batch * model.Heads * model.HeadDim],
                        new[] { batch, model.Heads, 1, model.HeadDim });
                }
            }
        }

        var generated = new List<int>();
        var nextToken = model.StartTokenId;
        var branchScalar = model.Decoder.InputMetadata[model.UseCacheBranch].Dimensions.Length == 0;
        for (var step = 0; step < MaxNewTokens; step++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var decoderIds = new DenseTensor<long>(new[] { (long)nextToken }, new[] { batch, 1 });
            var useCache = step > 0;
            var branch = branchScalar
                ? new DenseTensor<bool>(new[] { useCache }, Array.Empty<int>())
                : new DenseTensor<bool>(new[] { useCache }, new[] { 1 });

            var feeds = new List<NamedOnnxValue>(4 + past.Count)
            {
                NamedOnnxValue.CreateFromTensor(model.DecoderInputIds, decoderIds),
                NamedOnnxValue.CreateFromTensor(model.DecoderEncoderMask, mask),
                NamedOnnxValue.CreateFromTensor(model.DecoderEncoderStates, encoderStates),
                NamedOnnxValue.CreateFromTensor(model.UseCacheBranch, branch),
            };
            foreach (var (name, tensor) in past) feeds.Add(NamedOnnxValue.CreateFromTensor(name, tensor));

            using var results = model.Decoder.Run(feeds);
            var logits = results.First(result => result.Name == model.DecoderLogits).AsTensor<float>();
            var dims = logits.Dimensions.ToArray();
            var vocab = dims[^1];
            var tokenCount = dims.Length >= 3 ? dims[^2] : 1;
            var best = 0;
            var bestScore = float.NegativeInfinity;
            if (logits is DenseTensor<float> dense)
            {
                var scores = dense.Buffer.Span;
                var offset = dims.Length >= 3 ? (tokenCount - 1) * vocab : 0;
                for (var i = 0; i < vocab && offset + i < scores.Length; i++)
                {
                    var score = scores[offset + i];
                    if (score > bestScore) { bestScore = score; best = i; }
                }
            }
            else
            {
                for (var i = 0; i < vocab; i++)
                {
                    var score = dims.Length switch
                    {
                        3 => logits[0, tokenCount - 1, i],
                        2 => logits[0, i],
                        _ => logits[i],
                    };
                    if (score > bestScore) { bestScore = score; best = i; }
                }
            }

            foreach (var result in results)
            {
                if (!result.Name.StartsWith("present.", StringComparison.Ordinal)) continue;
                var inputName = "past_key_values." + result.Name["present.".Length..];
                if (inputName.Contains(".encoder.", StringComparison.Ordinal))
                {
                    // Cross-attention keys and values depend only on the encoder output and never
                    // change after the first pass. Copy them once and reuse those tensors every step.
                    if (step != 0) continue;
                }
                var tensor = result.AsTensor<float>();
                past[inputName] = new DenseTensor<float>(tensor.ToArray(), tensor.Dimensions.ToArray());
            }

            if (best == model.EosTokenId) break;
            generated.Add(best);
            nextToken = best;
        }

        return model.Tokenizer.Decode(generated);
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            foreach (var model in _models.Values)
            {
                model.Retired = true;
                if (model.Refs == 0) model.Dispose();
                else _retired.Add(model);
            }
            _models.Clear();
        }
    }
}
