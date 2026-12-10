using Voyara.SharedKernel.Results;

namespace Voyara.Application.Currency.Services;

/// <summary>The single entry point for converting between supported currencies.</summary>
public interface ICurrencyConverter
{
    /// <summary>
    /// Gets a quote for a pair. Fails when either currency is not supported or no rate is available.
    /// </summary>
    /// <param name="from">Source currency in any casing.</param>
    /// <param name="to">Target currency in any casing.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<Result<ExchangeQuote>> GetQuoteAsync(
        string from,
        string to,
        CancellationToken cancellationToken = default);
}
