using Voyara.SharedKernel.Results;

namespace Voyara.Application.Currency;

/// <summary>Expected errors of the currency feature.</summary>
public static class CurrencyErrors
{
    /// <summary>The requested currency does not exist in the supported list.</summary>
    /// <param name="code">The requested code.</param>
    public static Error NotFound(string code)
        => Error.NotFound("Currency.NotFound", $"Currency '{CurrencyCodes.Normalize(code)}' is not supported.");

    /// <summary>An input refers to a currency that is not supported.</summary>
    /// <param name="code">The requested code.</param>
    public static Error Unsupported(string code)
        => Error.Validation("Currency.Unsupported", $"Currency '{CurrencyCodes.Normalize(code)}' is not supported.");
}
