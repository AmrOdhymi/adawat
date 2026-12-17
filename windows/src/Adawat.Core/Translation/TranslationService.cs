namespace Adawat.Core.Translation;

/// <summary>
/// The single translation front door used by the translation window and screen translation.
/// It adds caching and batch translation and knows nothing about ONNX; swapping the provider
/// never touches the UI.
/// </summary>
public sealed class TranslationService
{
    private const int MaxCacheEntries = 600;
    private readonly ITranslationProvider _provider;
    private readonly object _gate = new();
    private readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);
    private readonly Queue<string> _cacheOrder = new();
    private bool _disposed;

    public TranslationPackStore Packs { get; }

    public ITranslationProvider Provider => _provider;

    public TranslationService(ITranslationProvider provider, TranslationPackStore packs)
    {
        _provider = provider;
        Packs = packs;
    }

    public bool IsAvailable(string? source, string? target)
    {
        var s = TranslationCatalog.Normalize(source);
        var t = TranslationCatalog.Normalize(target);
        return TranslationCatalog.Find(s, t) is not null && _provider.IsAvailable(s, t);
    }

    public async Task<string> TranslateAsync(string text, string source, string target, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var s = TranslationCatalog.Normalize(source);
        var t = TranslationCatalog.Normalize(target);
        if (TranslationCatalog.Find(s, t) is not { } pack)
            throw new TranslationException($"No offline language pack exists for {TranslationCatalog.Name(s)} → {TranslationCatalog.Name(t)}.");
        if (!_provider.IsAvailable(s, t))
            throw new TranslationPackMissingException(s, t);

        var key = $"{s}>{t}|{text}";
        lock (_gate)
        {
            if (_cache.TryGetValue(key, out var cached)) return cached;
        }

        var result = await _provider.TranslateAsync(new TranslationRequest(text, s, t), cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrEmpty(result))
        {
            lock (_gate)
            {
                if (!_cache.ContainsKey(key))
                {
                    _cache[key] = result;
                    _cacheOrder.Enqueue(key);
                    while (_cache.Count > MaxCacheEntries && _cacheOrder.Count > 0)
                    {
                        var oldest = _cacheOrder.Dequeue();
                        _cache.Remove(oldest);
                    }
                }
            }
        }
        return result;
    }

    /// <summary>Translates a list in order, reusing the cache. Used by screen translation and batch callers.</summary>
    public async Task<IReadOnlyList<string>> TranslateBatchAsync(
        IReadOnlyList<string> texts,
        string source,
        string target,
        IProgress<int>? progress,
        CancellationToken cancellationToken)
    {
        var results = new string[texts.Count];
        for (var i = 0; i < texts.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            results[i] = await TranslateAsync(texts[i], source, target, cancellationToken).ConfigureAwait(false);
            progress?.Report(i + 1);
        }
        return results;
    }

    /// <summary>Starts loading an installed pack in the background so the first translation does not wait for it.</summary>
    public Task WarmupAsync(string? source, string? target, CancellationToken cancellationToken = default)
    {
        var s = TranslationCatalog.Normalize(source);
        var t = TranslationCatalog.Normalize(target);
        if (TranslationCatalog.Find(s, t) is null || !_provider.IsAvailable(s, t)) return Task.CompletedTask;
        return _provider.WarmupAsync(s, t, cancellationToken);
    }

    public void ClearCache()
    {
        lock (_gate)
        {
            _cache.Clear();
            _cacheOrder.Clear();
        }
    }

    public void Shutdown()
    {
        if (_disposed) return;
        _disposed = true;
        Packs.CancelAll();
        ClearCache();
        if (_provider is IDisposable disposable) disposable.Dispose();
    }
}

/// <summary>The app-wide offline translation stack: pack store, service, and the single ONNX provider.</summary>
public static class TranslationRuntime
{
    public static TranslationPackStore Packs { get; } = new(TranslationCatalog.Packs);

    public static TranslationService Shared { get; } = new(new OfflineTranslationProvider(Packs), Packs);

    public static void Shutdown() => Shared.Shutdown();
}
