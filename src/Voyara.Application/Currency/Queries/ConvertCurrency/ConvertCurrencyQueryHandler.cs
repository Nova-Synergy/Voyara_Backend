using MediatR;
using Voyara.Application.Currency.Services;
using Voyara.Application.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Currency.Queries.ConvertCurrency;

/// <summary>Handles amount conversion.</summary>
public sealed class ConvertCurrencyQueryHandler
    : IRequestHandler<ConvertCurrencyQuery, Result<CurrencyConversionResponse>>
{
    private readonly ICurrencyConverter _converter;

    /// <summary>Creates the handler.</summary>
    public ConvertCurrencyQueryHandler(ICurrencyConverter converter) => _converter = converter;

    /// <inheritdoc />
    public async Task<Result<CurrencyConversionResponse>> Handle(
        ConvertCurrencyQuery request,
        CancellationToken cancellationToken)
    {
        var quote = await _converter.GetQuoteAsync(request.From, request.To, cancellationToken);
        if (quote.IsFailure)
            return Result.Failure<CurrencyConversionResponse>(quote.Error);

        var value = quote.Value;
        return new CurrencyConversionResponse(
            request.Amount,
            value.From,
            value.Convert(request.Amount),
            value.To,
            value.Rate,
            value.RetrievedAt,
            value.IsStale);
    }
}
