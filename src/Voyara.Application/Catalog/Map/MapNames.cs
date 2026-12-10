using Voyara.Application.Abstractions;

namespace Voyara.Application.Catalog.Map;

internal static class MapNames
{
    /// <summary>Name in the requested language, else English, else the first available one.</summary>
    public static string Resolve(IReadOnlyList<MapDestinationName> names, string? languageCode)
    {
        var code = languageCode?.Trim().ToLowerInvariant();
        var match = names.FirstOrDefault(n => n.LanguageCode == code)
                    ?? names.FirstOrDefault(n => n.LanguageCode == "en")
                    ?? names.FirstOrDefault();
        return match?.Name ?? string.Empty;
    }
}
