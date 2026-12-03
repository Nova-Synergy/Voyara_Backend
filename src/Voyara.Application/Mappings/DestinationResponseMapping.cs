using Voyara.Application.DTOs;
using Voyara.Application.Localization.Services;
using Voyara.Domain.Entities.Catalog;

namespace Voyara.Application.Mappings;

/// <summary>Maps destinations to localized read models.</summary>
public static class DestinationResponseMapping
{
    /// <summary>Creates the read model using the best translation for the given preferences.</summary>
    /// <param name="destination">Destination with its translations loaded.</param>
    /// <param name="languages">Requested codes, most preferred first; may be empty.</param>
    public static DestinationResponse ToResponse(this Destination destination, IEnumerable<string?>? languages)
    {
        var translation = DestinationTranslationSelector.Select(destination, languages);

        return new DestinationResponse(
            destination.Id,
            translation.Name,
            translation.Description,
            destination.Location.Latitude,
            destination.Location.Longitude,
            destination.Status.ToString(),
            translation.CultureNotes,
            translation.LanguageCode);
    }
}
