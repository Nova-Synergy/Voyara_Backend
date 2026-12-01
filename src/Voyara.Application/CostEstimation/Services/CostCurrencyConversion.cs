using Voyara.Application.Currency.Services;
using Voyara.Domain.ValueObjects;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.CostEstimation.Services;

/// <summary>Converts calculated cost lines and their range into the requested currency.</summary>
internal static class CostCurrencyConversion
{
    /// <summary>Converts lines and range that share one source currency.</summary>
    public static async Task<Result<(IReadOnlyList<CostLine> Lines, CostRange Range)>> ConvertCostsAsync(
        this ICurrencyConverter converter,
        IReadOnlyList<CostLine> lines,
        CostRange range,
        string targetCurrency,
        CancellationToken cancellationToken)
    {
        var quote = await converter.GetQuoteAsync(range.Minimum.Currency, targetCurrency, cancellationToken);
        if (quote.IsFailure)
            return Result.Failure<(IReadOnlyList<CostLine>, CostRange)>(quote.Error);

        var rate = quote.Value;

        IReadOnlyList<CostLine> converted = lines
            .Select(l => new CostLine(l.Category, l.Description, Money.Create(rate.Convert(l.Amount.Amount), rate.To)))
            .ToList();

        var convertedRange = CostRange.Create(
            Money.Create(rate.Convert(range.Minimum.Amount), rate.To),
            Money.Create(rate.Convert(range.Maximum.Amount), rate.To));

        return Result.Success((converted, convertedRange));
    }
}
