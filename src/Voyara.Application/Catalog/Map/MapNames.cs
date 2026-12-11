
using Voyara.Application.Abstractions;

namespace Voyara.Application.Catalog.Map;

/// <summary>
/// Resolves a destination name using the requested language,
/// falling back to English and then the first available name.
/// </summary>
internal static class MapNames
{
    /// <summary>
    /// Gets the name in the requested language, otherwise English,
    /// otherwise the first available name.
    /// </summary>
    public static string Resolve(
        IReadOnlyList<MapDestinationName> names,
        string? languageCode)
    {
        if (names.Count == 0)
            return string.Empty;

        var code = languageCode?.Trim().ToLowerInvariant();

        MapDestinationName? englishMatch = null;

        for (var i = 0; i < names.Count; i++)
        {
            var current = names[i];

            if (current.LanguageCode == code)
                return current.Name;

            if (englishMatch is null &&
                current.LanguageCode == "en")
            {
                englishMatch = current;
            }
        }

        return englishMatch?.Name ?? names[0].Name;
    }
}
