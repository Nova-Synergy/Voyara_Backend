namespace Voyara.Application.Abstractions.RateLimiting;

/// <summary>Result of an atomic distributed rate-limit request.</summary>
public sealed record RateLimitDecision(bool IsAllowed, TimeSpan RetryAfter);
