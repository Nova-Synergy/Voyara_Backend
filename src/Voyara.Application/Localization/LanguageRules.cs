using System.Text.RegularExpressions;

namespace Voyara.Application.Localization;

/// <summary>
/// Input limits for localization requests. They mirror the rules enforced by the Domain model, so bad input
/// is reported as a validation error instead of surfacing as an exception.
/// </summary>
public static partial class LanguageRules
{
    /// <summary>Maximum length of a language code.</summary>
    public const int MaxCodeLength = 10;

    /// <summary>Maximum length of a language display name.</summary>
    public const int MaxLanguageNameLength = 100;

    /// <summary>Maximum length of a translated destination name.</summary>
    public const int MaxTranslationNameLength = 200;

    /// <summary>Maximum length of a translated description or culture notes.</summary>
    public const int MaxTranslationTextLength = 4000;

    /// <summary>Returns whether the value looks like a language code such as en, ar or pt-br (any casing).</summary>
    /// <param name="code">The value to check; surrounding spaces are ignored.</param>
    public static bool IsValidCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return false;

        var normalized = code.Trim().ToLowerInvariant();
        return normalized.Length <= MaxCodeLength && CodePattern().IsMatch(normalized);
    }

    [GeneratedRegex("^[a-z]{2,3}(-[a-z0-9]{2,8})*$")]
    private static partial Regex CodePattern();
}
