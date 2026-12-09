using Microsoft.Extensions.Options;
using Voyara.Application.Currency;

namespace Voyara.Infrastructure.Currency;

/// <summary>Currency list read from configuration once at start-up.</summary>
public sealed class ConfiguredCurrencyCatalog : ICurrencyCatalog
{
    private static readonly SupportedCurrency[] BuiltIn =
    [
        new("AED", "UAE Dirham", "AED", 2),
        new("EGP", "Egyptian Pound", "E£", 2),
        new("EUR", "Euro", "€", 2),
        new("GBP", "British Pound", "£", 2),
        new("JPY", "Japanese Yen", "¥", 0),
        new("KWD", "Kuwaiti Dinar", "KD", 3),
        new("SAR", "Saudi Riyal", "SAR", 2),
        new("USD", "US Dollar", "$", 2)
    ];

    private readonly IReadOnlyList<SupportedCurrency> _currencies;

    /// <summary>Creates the catalog; malformed and duplicated entries are skipped.</summary>
    /// <param name="options">Currency settings.</param>
    public ConfiguredCurrencyCatalog(IOptions<CurrencyOptions> options)
    {
        var configured = options.Value.Supported
            .Where(c => CurrencyCodes.IsWellFormed(c.Code))
            .Select(c => new SupportedCurrency(
                CurrencyCodes.Normalize(c.Code),
                string.IsNullOrWhiteSpace(c.Name) ? CurrencyCodes.Normalize(c.Code) : c.Name.Trim(),
                string.IsNullOrWhiteSpace(c.Symbol) ? CurrencyCodes.Normalize(c.Code) : c.Symbol.Trim(),
                Math.Clamp(c.DecimalPlaces, 0, 4)))
            .DistinctBy(c => c.Code)
            .ToList();

        // The default currency must always exist because the cost tariffs are expressed in it.
        if (configured.Count > 0 && configured.All(c => c.Code != CurrencyCodes.Default))
            configured.Add(BuiltIn.Single(c => c.Code == CurrencyCodes.Default));

        _currencies = (configured.Count > 0 ? configured : BuiltIn.ToList())
            .OrderBy(c => c.Code, StringComparer.Ordinal)
            .ToList();
    }

    /// <inheritdoc />
    public IReadOnlyList<SupportedCurrency> GetAll() => _currencies;

    /// <inheritdoc />
    public SupportedCurrency? Find(string? code)
    {
        var normalized = CurrencyCodes.Normalize(code);
        return _currencies.FirstOrDefault(c => c.Code == normalized);
    }
}
