using Voyara.Application.Abstractions;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Currency.Services;

/// <summary>Converts using the supported currency list and the cached exchange rate provider.</summary>
public sealed class CurrencyConverter : ICurrencyConverter
{
    private readonly ICurrencyCatalog _catalog;
    private readonly IExchangeRateProvider _provider;
    private readonly IExchangeRateCache _cache;
    private readonly IDateTime _clock;

    /// <summary>Creates the converter.</summary>
    public CurrencyConverter(
        ICurrencyCatalog catalog,
        IExchangeRateProvider provider,
        IExchangeRateCache cache,
        IDateTime clock)
    {
        _catalog = catalog;
        _provider = provider;
        _cache = cache;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<Result<ExchangeQuote>> GetQuoteAsync(
        string from,
        string to,
        CancellationToken cancellationToken = default)
    {
        var source = _catalog.Find(from);
        if (source is null)
            return Result.Failure<ExchangeQuote>(CurrencyErrors.Unsupported(from));

        var target = _catalog.Find(to);
        if (target is null)
            return Result.Failure<ExchangeQuote>(CurrencyErrors.Unsupported(to));

        if (source.Code == target.Code)
            return new ExchangeQuote(source.Code, target.Code, 1m, target.DecimalPlaces, null, false);

        var rate = await _provider.GetRateAsync(source.Code, target.Code, cancellationToken);
        if (rate.IsFailure)
            return Result.Failure<ExchangeQuote>(rate.Error);

        var cached = _cache.Find(source.Code, target.Code);

        return new ExchangeQuote(
            source.Code,
            target.Code,
            rate.Value,
            target.DecimalPlaces,
            cached?.RetrievedAt,
            cached is not null && cached.ExpiresAt <= _clock.UtcNow);
    }
}
