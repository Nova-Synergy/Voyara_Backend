using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Voyara.Application.Abstractions;
using Voyara.SharedKernel.Results;

namespace Voyara.Infrastructure.Currency;

/// <summary>
/// Decorator caching rates in memory. A fresh rate is served without calling the provider; an expired one
/// is refreshed, and is still served as a fallback while the provider fails, up to a maximum age.
/// </summary>
public sealed class CachedExchangeRateProvider : IExchangeRateProvider, IExchangeRateCache
{
    private readonly IExchangeRateProvider _inner;
    private readonly ILogger<CachedExchangeRateProvider> _logger;
    private readonly IDateTime _clock;
    private readonly TimeSpan _freshFor;
    private readonly TimeSpan _maxAge;
    private readonly ConcurrentDictionary<(string Base, string Target), CachedExchangeRate> _rates = new();

    /// <summary>Creates the decorator.</summary>
    /// <param name="inner">Provider that supplies the rates.</param>
    /// <param name="logger">Logger.</param>
    /// <param name="clock">Clock.</param>
    /// <param name="freshFor">How long a rate is served without asking the provider again.</param>
    /// <param name="maxAge">Oldest rate that may be served while the provider fails.</param>
    public CachedExchangeRateProvider(
        IExchangeRateProvider inner,
        ILogger<CachedExchangeRateProvider> logger,
        IDateTime clock,
        TimeSpan freshFor,
        TimeSpan maxAge)
    {
        _inner = inner;
        _logger = logger;
        _clock = clock;
        _freshFor = freshFor;
        _maxAge = maxAge;
    }

    /// <inheritdoc />
    public async Task<Result<decimal>> GetRateAsync(
        string baseCurrency,
        string targetCurrency,
        CancellationToken cancellationToken = default)
    {
        var key = Key(baseCurrency, targetCurrency);

        if (key.Base == key.Target)
            return Result.Success(1m);

        if (_rates.TryGetValue(key, out var cached) && _clock.UtcNow < cached.ExpiresAt)
            return Result.Success(cached.Rate);

        var result = await _inner.GetRateAsync(key.Base, key.Target, cancellationToken);

        if (result.IsSuccess)
        {
            var now = _clock.UtcNow;
            _rates[key] = new CachedExchangeRate(key.Base, key.Target, result.Value, now, now + _freshFor);
            return result;
        }

        if (cached is not null && _clock.UtcNow - cached.RetrievedAt <= _maxAge)
        {
            _logger.LogWarning(
                "FX provider failed for {Base}->{Target}; serving rate retrieved at {RetrievedAt}",
                key.Base,
                key.Target,
                cached.RetrievedAt);
            return Result.Success(cached.Rate);
        }

        return result;
    }

    /// <inheritdoc />
    public CachedExchangeRate? Find(string baseCurrency, string targetCurrency)
        => _rates.GetValueOrDefault(Key(baseCurrency, targetCurrency));

    /// <inheritdoc />
    public IReadOnlyList<CachedExchangeRate> GetAll()
        => _rates.Values
            .OrderBy(r => r.BaseCurrency, StringComparer.Ordinal)
            .ThenBy(r => r.TargetCurrency, StringComparer.Ordinal)
            .ToList();

    /// <inheritdoc />
    public int Clear(string? currency = null)
    {
        var code = currency?.Trim().ToUpperInvariant();
        var removed = 0;

        foreach (var key in _rates.Keys)
        {
            if ((code is null || key.Base == code || key.Target == code) && _rates.TryRemove(key, out _))
                removed++;
        }

        return removed;
    }

    private static (string Base, string Target) Key(string baseCurrency, string targetCurrency)
        => (baseCurrency.Trim().ToUpperInvariant(), targetCurrency.Trim().ToUpperInvariant());
}
