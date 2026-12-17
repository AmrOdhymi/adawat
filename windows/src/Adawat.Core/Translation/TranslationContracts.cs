namespace Adawat.Core.Translation;

/// <summary>One translation request. Language codes are ISO 639-1 such as <c>en</c> and <c>ar</c>.</summary>
public sealed record TranslationRequest(string Text, string Source, string Target);

/// <summary>The contract every translation engine implements. The UI and screen translation only talk to this.</summary>
public interface ITranslationProvider
{
    string Id { get; }

    /// <summary>True when a pack or service for this pair is ready to translate.</summary>
    bool IsAvailable(string source, string target);

    Task<string> TranslateAsync(TranslationRequest request, CancellationToken cancellationToken);

    /// <summary>Preloads an installed pack in the background; a no-op when the provider has nothing to warm.</summary>
    Task WarmupAsync(string source, string target, CancellationToken cancellationToken = default) => Task.CompletedTask;
}

/// <summary>A translation failed for a reason worth showing to the user.</summary>
public class TranslationException : Exception
{
    public TranslationException(string message) : base(message) { }
    public TranslationException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>The requested language pair has not been downloaded yet.</summary>
public sealed class TranslationPackMissingException : TranslationException
{
    public string SourceCode { get; }
    public string TargetCode { get; }

    public TranslationPackMissingException(string source, string target)
        : base($"The {TranslationCatalog.Name(source)} → {TranslationCatalog.Name(target)} language pack is not installed.")
    {
        SourceCode = source;
        TargetCode = target;
    }
}
