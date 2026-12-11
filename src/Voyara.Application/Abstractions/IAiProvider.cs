namespace Voyara.Application.Abstractions;

/// <summary>Adapter contract for AI completion services (e.g. the travel assistant).</summary>
public interface IAiProvider
{
    /// <summary>Returns the assistant's completion and token usage when supplied by the provider.</summary>
    Task<AiCompletion> GetCompletionAsync(string prompt, CancellationToken cancellationToken = default);
}
