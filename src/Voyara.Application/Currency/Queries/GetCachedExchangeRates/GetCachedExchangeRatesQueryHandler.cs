using MediatR;
using Voyara.Application.Abstractions;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Currency.Queries.GetCachedExchangeRates;

/// <summary>Handles listing the cached exchange rates.</summary>
public sealed class GetCachedExchangeRatesQueryHandler
    : IRequestHandler<GetCachedExchangeRatesQuery, Result<IReadOnlyList<CachedExchangeRate>>>
{
    private readonly IExchangeRateCache _cache;

    /// <summary>Creates the handler.</summary>
    public GetCachedExchangeRatesQueryHandler(IExchangeRateCache cache) => _cache = cache;

    /// <inheritdoc />
    public Task<Result<IReadOnlyList<CachedExchangeRate>>> Handle(
        GetCachedExchangeRatesQuery request,
        CancellationToken cancellationToken)
        => Task.FromResult(Result.Success(_cache.GetAll()));
}
