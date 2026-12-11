using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Voyara.Application.Abstractions;

namespace Voyara.Infrastructure.Caching;

/// <summary>
/// Redis-backed cache with tag sets for group invalidation.
/// Fails open when Redis is unavailable or cached payloads cannot be deserialized.
/// </summary>
public sealed class RedisCacheService : ICacheService
{
    private const string TagPrefix = "voyara:tag:";
    private static readonly TimeSpan DefaultTagExpiration = TimeSpan.FromHours(24);

    private readonly object _sync = new();
    private readonly string? _connectionString;
    private readonly ILogger<RedisCacheService> _logger;
    private IConnectionMultiplexer? _multiplexer;

    /// <summary>Creates the cache service using an existing multiplexer (primarily for tests).</summary>
    public RedisCacheService(IConnectionMultiplexer multiplexer, ILogger<RedisCacheService>? logger = null)
    {
        _multiplexer = multiplexer;
        _logger = logger ?? NullLogger<RedisCacheService>.Instance;
    }

    /// <summary>Creates the cache service with lazy, fail-open Redis connection management.</summary>
    public RedisCacheService(IOptions<RedisOptions> options, ILogger<RedisCacheService> logger)
    {
        _connectionString = options.Value.ConnectionString;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var database = TryGetDatabase();
        if (database is null)
        {
            return default;
        }

        try
        {
            var value = await database.StringGetAsync(key);
            if (!value.HasValue)
            {
                return default;
            }

            return JsonSerializer.Deserialize<T>((string)value!);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to deserialize cached value for key '{CacheKey}'; treating as cache miss.", key);
            return default;
        }
        catch (NotSupportedException ex)
        {
            _logger.LogWarning(ex, "Unsupported cached type for key '{CacheKey}'; treating as cache miss.", key);
            return default;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Redis GET failed for key '{CacheKey}'; treating as cache miss.", key);
            return default;
        }
    }

    /// <inheritdoc />
    public async Task SetAsync(
        string key,
        object value,
        TimeSpan? expiration = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        var database = TryGetDatabase();
        if (database is null)
        {
            return;
        }

        try
        {
            await database.StringSetAsync(key, JsonSerializer.Serialize(value), expiration);

            if (tags is not null)
            {
                var tagTtl = expiration.HasValue && expiration.Value > DefaultTagExpiration
                    ? expiration.Value
                    : DefaultTagExpiration;

                foreach (var tag in tags)
                {
                    var tagKey = TagPrefix + tag;
                    await database.SetAddAsync(tagKey, key);
                    await database.KeyExpireAsync(tagKey, tagTtl, CommandFlags.FireAndForget);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Redis SET failed for key '{CacheKey}'; skipping cache write.", key);
        }
    }

    /// <inheritdoc />
    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        var database = TryGetDatabase();
        if (database is null)
        {
            return;
        }

        try
        {
            await database.KeyDeleteAsync(key);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Redis DEL failed for key '{CacheKey}'.", key);
        }
    }

    /// <inheritdoc />
    public async Task RemoveByTagAsync(string tag, CancellationToken cancellationToken = default)
    {
        var database = TryGetDatabase();
        if (database is null)
        {
            return;
        }

        try
        {
            var tagKey = TagPrefix + tag;
            var members = await database.SetMembersAsync(tagKey);

            if (members.Length > 0)
            {
                var keys = members.Select(m => (RedisKey)(string)m!).ToArray();
                await database.KeyDeleteAsync(keys);
            }

            await database.KeyDeleteAsync(tagKey);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Redis tag invalidation failed for tag '{CacheTag}'.", tag);
        }
    }

    private IDatabase? TryGetDatabase()
    {
        try
        {
            var mux = _multiplexer;
            if (mux is null)
            {
                if (string.IsNullOrWhiteSpace(_connectionString))
                {
                    return null;
                }

                lock (_sync)
                {
                    if (_multiplexer is null)
                    {
                        var config = ConfigurationOptions.Parse(_connectionString);
                        config.AbortOnConnectFail = false;
                        _multiplexer = ConnectionMultiplexer.Connect(config);
                    }

                    mux = _multiplexer;
                }
            }

            return mux.IsConnected ? mux.GetDatabase() : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis connection unavailable; failing open.");
            return null;
        }
    }
}
