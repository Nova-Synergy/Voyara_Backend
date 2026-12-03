using Voyara.Domain.ValueObjects;

namespace Voyara.Application.Localization.Services;

/// <summary>Language selection: turns what a caller asked for into an ordered list of codes to try.</summary>
public static class LanguagePreferences
{
    private const int MaxPreferences = 5;

    /// <summary>The platform's default language, used when none of the requested languages is available.</summary>
    public static string DefaultCode => LanguageCode.English.Value;

    /// <summary>
    /// Cleans the requested codes: trims and lower-cases them, accepts "_" as a separator, drops malformed
    /// values and duplicates, and keeps at most five, in the original order of preference.
    /// </summary>
    /// <param name="requested">Requested codes, most preferred first.</param>
    /// <returns>The normalized codes; empty when nothing usable was requested.</returns>
    public static IReadOnlyList<string> Normalize(IEnumerable<string?>? requested)
        => (requested ?? [])
            .Select(code => code?.Trim().Replace('_', '-').ToLowerInvariant())
            .Where(LanguageRules.IsValidCode)
            .Select(code => code!)
            .Distinct()
            .Take(MaxPreferences)
            .ToList();

    /// <summary>
    /// Builds the lookup order: every preference is followed by its base language, so "ar-eg" also tries "ar"
    /// before moving on to the next preference.
    /// </summary>
    /// <param name="requested">Requested codes, most preferred first.</param>
    public static IReadOnlyList<string> Expand(IEnumerable<string?>? requested)
        => Normalize(requested)
            .SelectMany(code => new[] { code, code.Split('-')[0] })
            .Distinct()
            .ToList();
}
