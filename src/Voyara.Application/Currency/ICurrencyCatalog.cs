namespace Voyara.Application.Currency;

/// <summary>The currencies supported by the platform; the list is managed through configuration.</summary>
public interface ICurrencyCatalog
{
    /// <summary>Gets every supported currency ordered by code.</summary>
    IReadOnlyList<SupportedCurrency> GetAll();

    /// <summary>Finds a supported currency.</summary>
    /// <param name="code">ISO 4217 code in any casing.</param>
    /// <returns>The currency, or <see langword="null"/> when it is not supported.</returns>
    SupportedCurrency? Find(string? code);
}
