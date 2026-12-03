namespace Voyara.Application.Currency.Services;

/// <summary>A rate ready to be applied to amounts.</summary>
/// <param name="From">Source currency.</param>
/// <param name="To">Target currency.</param>
/// <param name="Rate">Value of one unit of the source currency in the target currency.</param>
/// <param name="DecimalPlaces">Decimals of the target currency.</param>
/// <param name="RetrievedAt">When the rate was obtained; null when both currencies are the same.</param>
/// <param name="IsStale">True when an expired cached rate is being used.</param>
public sealed record ExchangeQuote(
    string From,
    string To,
    decimal Rate,
    int DecimalPlaces,
    DateTimeOffset? RetrievedAt,
    bool IsStale)
{
    /// <summary>Converts an amount and rounds it to the decimals of the target currency (half away from zero).</summary>
    /// <param name="amount">Amount in the source currency.</param>
    public decimal Convert(decimal amount)
        => Math.Round(amount * Rate, DecimalPlaces, MidpointRounding.AwayFromZero);
}
