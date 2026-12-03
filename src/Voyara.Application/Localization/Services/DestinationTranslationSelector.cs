using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.Localization;

namespace Voyara.Application.Localization.Services;

/// <summary>Picks the translation of a destination that best matches the caller's language preferences.</summary>
public static class DestinationTranslationSelector
{
    /// <summary>
    /// Returns the first translation matching a preference or its base language. When none matches, the
    /// Domain fallback applies: the default language (English), then the first available translation.
    /// </summary>
    /// <param name="destination">Destination with its translations loaded.</param>
    /// <param name="preferences">Requested codes, most preferred first; may be empty.</param>
    public static DestinationTranslation Select(Destination destination, IEnumerable<string?>? preferences)
    {
        ArgumentNullException.ThrowIfNull(destination);

        foreach (var code in LanguagePreferences.Expand(preferences))
        {
            var match = destination.Translations.FirstOrDefault(t => t.LanguageCode == code);
            if (match is not null)
                return match;
        }

        return destination.GetTranslation(LanguagePreferences.DefaultCode);
    }
}
