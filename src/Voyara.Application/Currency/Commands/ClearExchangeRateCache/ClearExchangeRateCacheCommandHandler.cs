using MediatR;
using Voyara.Application.Abstractions;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Currency.Commands.ClearExchangeRateCache;

/// <summary>Handles clearing the exchange rate cache.</summary>
public sealed class ClearExchangeRateCacheCommandHandler
    : IRequestHandler<ClearExchangeRateCacheCommand, Result<int>>
{
    private readonly IExchangeRateCache _cache;
    private readonly ICurrencyCatalog _catalog;

    /// <summary>Creates the handler.</summary>
    public ClearExchangeRateCacheCommandHandler(IExchangeRateCache cache, ICurrencyCatalog catalog)
    {
        _cache = cache;
        _catalog = catalog;
    }

    /// <inheritdoc />
    public Task<Result<int>> Handle(ClearExchangeRateCacheCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Currency))
            return Task.FromResult(Result.Success(_cache.Clear()));

        var currency = _catalog.Find(request.Currency);

        return Task.FromResult(currency is null
            ? Result.Failure<int>(CurrencyErrors.NotFound(request.Currency))
            : Result.Success(_cache.Clear(currency.Code)));
    }
}
