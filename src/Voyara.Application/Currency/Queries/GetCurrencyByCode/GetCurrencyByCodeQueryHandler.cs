using MediatR;
using Voyara.Application.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Currency.Queries.GetCurrencyByCode;

/// <summary>Handles single currency lookups.</summary>
public sealed class GetCurrencyByCodeQueryHandler
    : IRequestHandler<GetCurrencyByCodeQuery, Result<CurrencyResponse>>
{
    private readonly ICurrencyCatalog _catalog;

    /// <summary>Creates the handler.</summary>
    public GetCurrencyByCodeQueryHandler(ICurrencyCatalog catalog) => _catalog = catalog;

    /// <inheritdoc />
    public Task<Result<CurrencyResponse>> Handle(GetCurrencyByCodeQuery request, CancellationToken cancellationToken)
    {
        var currency = _catalog.Find(request.Code);

        return Task.FromResult(currency is null
            ? Result.Failure<CurrencyResponse>(CurrencyErrors.NotFound(request.Code))
            : Result.Success(new CurrencyResponse(
                currency.Code, currency.Name, currency.Symbol, currency.DecimalPlaces)));
    }
}
