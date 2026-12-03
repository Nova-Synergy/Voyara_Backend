namespace Voyara.Application.Currency;

/// <summary>Helpers for ISO 4217 currency codes.</summary>
public static class CurrencyCodes
{
    /// <summary>Currency used when a caller does not ask for one; the built-in cost tariffs are expressed in it.</summary>
    public const string Default = "USD";

    /// <summary>Returns the code trimmed and upper-cased, or an empty string when none was given.</summary>
    /// <param name="code">The raw code.</param>
    public static string Normalize(string? code) => code?.Trim().ToUpperInvariant() ?? string.Empty;

    /// <summary>Returns whether the value is made of three ASCII letters.</summary>
    /// <param name="code">The raw code; casing and surrounding spaces are ignored.</param>
    public static bool IsWellFormed(string? code)
    {
        var normalized = Normalize(code);
        return normalized.Length == 3 && normalized.All(char.IsAsciiLetterUpper);
    }
}
