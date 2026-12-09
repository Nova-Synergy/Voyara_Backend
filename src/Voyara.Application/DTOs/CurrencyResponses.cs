namespace Voyara.Application.DTOs;

/// <summary>Read model of a supported currency.</summary>
/// <param name="Code">ISO 4217 code.</param>
/// <param name="Name">English display name.</param>
/// <param name="Symbol">Display symbol.</param>
/// <param name="DecimalPlaces">Decimals used when rounding amounts.</param>
public sealed record CurrencyResponse(string Code, string Name, string Symbol, int DecimalPlaces);

/// <summary>Read model of an exchange rate.</summary>
/// <param name="From">Source currency.</param>
/// <param name="To">Target currency.</param>
/// <param name="Rate">Value of one unit of the source currency in the target currency.</param>
/// <param name="RetrievedAt">When the rate was obtained; null when both currencies are the same.</param>
/// <param name="IsStale">True when the provider failed and an expired cached rate was used.</param>
public sealed record ExchangeRateResponse(
    string From,
    string To,
    decimal Rate,
    DateTimeOffset? RetrievedAt,
    bool IsStale);

/// <summary>Read model of a converted amount.</summary>
/// <param name="Amount">The original amount.</param>
/// <param name="From">Source currency.</param>
/// <param name="ConvertedAmount">The amount in the target currency, rounded to its decimals.</param>
/// <param name="To">Target currency.</param>
/// <param name="Rate">Rate that was applied.</param>
/// <param name="RetrievedAt">When the rate was obtained; null when both currencies are the same.</param>
/// <param name="IsStale">True when an expired cached rate was used.</param>
public sealed record CurrencyConversionResponse(
    decimal Amount,
    string From,
    decimal ConvertedAmount,
    string To,
    decimal Rate,
    DateTimeOffset? RetrievedAt,
    bool IsStale);
