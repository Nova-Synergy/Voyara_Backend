using System.Security.Cryptography;
using System.Text;
using StackExchange.Redis;
using Voyara.Application.Abstractions.RateLimiting;

namespace Voyara.Infrastructure.RateLimiting;

/// <summary>Implements atomic fixed-window quotas on Redis for all API replicas.</summary>
public sealed class RedisRateLimitStore : IRateLimitStore
{
    private const string ConsumeScript = """
        local count = redis.call('INCR', KEYS[1])
        if count == 1 then redis.call('PEXPIRE', KEYS[1], ARGV[1]) end
        return count
        """;

    private readonly IConnectionMultiplexer _connectionMultiplexer;

    /// <summary>Creates the store.</summary>
    public RedisRateLimitStore(IConnectionMultiplexer connectionMultiplexer)
        => _connectionMultiplexer = connectionMultiplexer;

    /// <inheritdoc />
    public async Task<RateLimitDecision> ConsumeAsync(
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
        var bucketHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(bucket)));
        var key = (RedisKey)$"voyara:rate:{bucketHash}:{windowNumber}";
        var count = (long)await _connectionMultiplexer.GetDatabase().ScriptEvaluateAsync(
            ConsumeScript,
            [key],
            [(RedisValue)windowMilliseconds]);

        cancellationToken.ThrowIfCancellationRequested();
        return new RateLimitDecision(count <= permitLimit, retryAfter);
    }
}
