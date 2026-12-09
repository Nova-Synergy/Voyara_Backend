namespace Voyara.Infrastructure.Currency;

/// <summary>Currency settings bound from configuration (section "Currency").</summary>
public sealed class CurrencyOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Currency";

    /// <summary>Value of <see cref="Provider"/> that selects the offline development rates.</summary>
    public const string StubProvider = "Stub";

    /// <summary>"Http" for live rates, or "Stub" for the offline development rates.</summary>
    public string Provider { get; set; } = "Http";

    /// <summary>Base address of the live rate service.</summary>
    public string ProviderBaseUrl { get; set; } = "https://open.er-api.com/";

    /// <summary>Timeout of one call to the live rate service, in seconds.</summary>
    public int TimeoutSeconds { get; set; } = 10;

    /// <summary>How long a retrieved rate is served without asking the provider again, in minutes.</summary>
    public int FreshMinutes { get; set; } = 60;

    /// <summary>Oldest rate that may still be served while the provider is failing, in hours.</summary>
    public int MaxStaleHours { get; set; } = 48;

    /// <summary>Supported currencies; when empty, a built-in list is used.</summary>
    public List<CurrencyDefinition> Supported { get; set; } = [];
}

/// <summary>One configured currency.</summary>
public sealed class CurrencyDefinition
{
    /// <summary>ISO 4217 code.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>English display name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Display symbol.</summary>
    public string Symbol { get; set; } = string.Empty;

    /// <summary>Decimals used when rounding amounts.</summary>
    public int DecimalPlaces { get; set; } = 2;
}
