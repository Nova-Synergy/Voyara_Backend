namespace Voyara.Application.Currency;

/// <summary>A currency the platform accepts.</summary>
/// <param name="Code">ISO 4217 code, for example EGP.</param>
/// <param name="Name">English display name.</param>
/// <param name="Symbol">Display symbol.</param>
/// <param name="DecimalPlaces">Number of decimals amounts in this currency are rounded to.</param>
public sealed record SupportedCurrency(string Code, string Name, string Symbol, int DecimalPlaces);
