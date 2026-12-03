using MediatR;
using Voyara.Application.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Currency.Queries.GetSupportedCurrencies;

/// <summary>Handles listing the supported currencies.</summary>
public sealed class GetSupportedCurrenciesQueryHandler
    : IRequestHandler<GetSupportedCurrenciesQuery, Result<IReadOnlyList<CurrencyResponse>>>
{
    private readonly ICurrencyCatalog _catalog;

    /// <summary>Creates the handler.</summary>
    public GetSupportedCurrenciesQueryHandler(ICurrencyCatalog catalog) => _catalog = catalog;

    /// <inheritdoc />
    public Task<Result<IReadOnlyList<CurrencyResponse>>> Handle(
        GetSupportedCurrenciesQuery request,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<CurrencyResponse> currencies = _catalog.GetAll()
            .Select(c => new CurrencyResponse(c.Code, c.Name, c.Symbol, c.DecimalPlaces))
            .ToList();

        return Task.FromResult(Result.Success(currencies));
    }
}
