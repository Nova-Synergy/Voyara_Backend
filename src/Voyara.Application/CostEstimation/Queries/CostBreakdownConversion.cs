using Voyara.Application.Currency.Services;
using Voyara.Application.DTOs;

namespace Voyara.Application.CostEstimation.Queries;

/// <summary>Applies an exchange quote to breakdown read models, keeping totals equal to the sum of their lines.</summary>
internal static class CostBreakdownConversion
{
    /// <summary>Converts cost lines.</summary>
    public static List<CostLineResponse> Convert(this ExchangeQuote quote, IEnumerable<CostLineResponse> lines)
        => lines
            .Select(l => l with { Amount = quote.Convert(l.Amount), Currency = quote.To })
            .ToList();

    /// <summary>Converts categories; each total is the sum of its converted lines.</summary>
    public static List<CategoryCostEstimateResponse> Convert(
        this ExchangeQuote quote,
        IEnumerable<CategoryCostEstimateResponse> categories)
        => categories
            .Select(c =>
            {
                var lines = quote.Convert(c.Lines);
                return c with
                {
                    TotalAmount = lines.Sum(l => l.Amount),
                    MinAmount = quote.Convert(c.MinAmount),
                    MaxAmount = quote.Convert(c.MaxAmount),
                    Currency = quote.To,
                    Lines = lines
                };
            })
            .ToList();
}
