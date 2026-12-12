
using Microsoft.Extensions.Logging;
using Voyara.Application.Abstractions;

namespace Voyara.Infrastructure.Ai;

/// <summary>
/// Decorator recording provider-reported AI usage for observability.
/// </summary>
public sealed class UsageLoggingAiProvider : IAiProvider
{
    private readonly IAiProvider _inner;
    private readonly ILogger<UsageLoggingAiProvider> _logger;

    /// <summary>
    /// Creates the decorator.
    /// </summary>
    public UsageLoggingAiProvider(
        IAiProvider inner,
        ILogger<UsageLoggingAiProvider> logger)
    {
        _inner = inner;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<AiCompletion> GetCompletionAsync(
        string prompt,
        CancellationToken cancellationToken = default)
    {
        var completion = await _inner.GetCompletionAsync(
            prompt,
            cancellationToken);

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "AI usage: prompt {PromptLength} chars, completion {CompletionLength} chars",
                prompt.Length,
                completion.Content.Length);

            _logger.LogInformation(
                "AI provider-reported token usage: {TokensUsed}",
                completion.TokensUsed);
        }

        return completion;
    }
}
