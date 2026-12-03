namespace Voyara.Application.Abstractions;

/// <summary>A rate held by the exchange rate cache.</summary>
/// <param name="BaseCurrency">Source currency.</param>
/// <param name="TargetCurrency">Target currency.</param>
/// <param name="Rate">Value of one unit of the base currency in the target currency.</param>
/// <param name="RetrievedAt">When the provider returned the rate.</param>
/// <param name="ExpiresAt">After this moment the provider is asked again.</param>
public sealed record CachedExchangeRate(
    string BaseCurrency,
    string TargetCurrency,
    decimal Rate,
    DateTimeOffset RetrievedAt,
    DateTimeOffset ExpiresAt);

/// <summary>Management access to the cached exchange rates.</summary>
public interface IExchangeRateCache
{
    /// <summary>Finds the cached rate of a pair, whether fresh or expired.</summary>
    /// <param name="baseCurrency">Source currency in any casing.</param>
    /// <param name="targetCurrency">Target currency in any casing.</param>
    CachedExchangeRate? Find(string baseCurrency, string targetCurrency);

    /// <summary>Gets every cached rate ordered by pair.</summary>
    IReadOnlyList<CachedExchangeRate> GetAll();

    /// <summary>Removes cached rates so they are requested from the provider again.</summary>
    /// <param name="currency">Limits removal to pairs containing this currency; null removes everything.</param>
    /// <returns>The number of removed rates.</returns>
    int Clear(string? currency = null);
}
