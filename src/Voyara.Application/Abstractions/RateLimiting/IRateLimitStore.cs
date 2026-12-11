namespace Voyara.Application.Abstractions.RateLimiting;

/// <summary>Atomically consumes a fixed-window request quota shared by all application replicas.</summary>
public interface IRateLimitStore
{
    /// <summary>Consumes one request from the specified bucket, or reports the remaining wait when exhausted.</summary>
    Task<RateLimitDecision> ConsumeAsync(
        string bucket,
        int permitLimit,
        TimeSpan window,
        CancellationToken cancellationToken = default);
}
