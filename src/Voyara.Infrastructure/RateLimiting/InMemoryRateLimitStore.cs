using System.Collections.Concurrent;
using Voyara.Application.Abstractions.RateLimiting;

namespace Voyara.Infrastructure.RateLimiting;

/// <summary>
/// Process-local fixed-window quota store for LOCAL DEVELOPMENT ONLY (no Redis needed).
/// Counters are not shared between replicas and are lost on restart, so never use it in production.
/// </summary>
public sealed class InMemoryRateLimitStore : IRateLimitStore
{
    private readonly ConcurrentDictionary<string, (long Window, int Count)> _buckets = new();

    /// <inheritdoc />
    public Task<RateLimitDecision> ConsumeAsync(
        string bucket,
        int permitLimit,
        TimeSpan window,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bucket);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(permitLimit);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(window, TimeSpan.Zero);
        cancellationToken.ThrowIfCancellationRequested();

        var windowMilliseconds = checked((long)Math.Ceiling(window.TotalMilliseconds));
        var nowMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var windowNumber = nowMilliseconds / windowMilliseconds;
        var retryAfter = TimeSpan.FromMilliseconds(windowMilliseconds - (nowMilliseconds % windowMilliseconds));

        var entry = _buckets.AddOrUpdate(
            bucket,
            _ => (windowNumber, 1),
            (_, current) => current.Window == windowNumber
                ? (current.Window, current.Count + 1)
                : (windowNumber, 1));

        // Drop stale windows now and then so the dictionary cannot grow without bound.
        if (_buckets.Count > 10_000)
        {
            foreach (var pair in _buckets)
            {
                if (pair.Value.Window != windowNumber)
                {
                    _buckets.TryRemove(pair.Key, out _);
                }
            }
        }

        return Task.FromResult(new RateLimitDecision(entry.Count <= permitLimit, retryAfter));
    }
}
