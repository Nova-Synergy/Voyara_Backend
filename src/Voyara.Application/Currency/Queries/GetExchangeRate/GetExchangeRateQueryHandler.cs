using MediatR;
using Voyara.Application.Currency.Services;
using Voyara.Application.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Currency.Queries.GetExchangeRate;

/// <summary>Handles exchange rate retrieval.</summary>
public sealed class GetExchangeRateQueryHandler
    : IRequestHandler<GetExchangeRateQuery, Result<ExchangeRateResponse>>
{
    private readonly ICurrencyConverter _converter;

    /// <summary>Creates the handler.</summary>
    public GetExchangeRateQueryHandler(ICurrencyConverter converter) => _converter = converter;

    /// <inheritdoc />
    public async Task<Result<ExchangeRateResponse>> Handle(
        GetExchangeRateQuery request,
        CancellationToken cancellationToken)
    {
        var quote = await _converter.GetQuoteAsync(request.From, request.To, cancellationToken);
        if (quote.IsFailure)
            return Result.Failure<ExchangeRateResponse>(quote.Error);

        var value = quote.Value;
        return new ExchangeRateResponse(value.From, value.To, value.Rate, value.RetrievedAt, value.IsStale);
    }
}
