using Voyara.Domain.Entities.Localization;

namespace Voyara.Application.DTOs;

/// <summary>Read model of one translation of a destination.</summary>
/// <param name="DestinationId">Identifier of the destination.</param>
/// <param name="LanguageCode">Language of the texts.</param>
/// <param name="Name">Localized name.</param>
/// <param name="Description">Localized description.</param>
/// <param name="CultureNotes">Localized cultural tips.</param>
public sealed record DestinationTranslationResponse(
    Guid DestinationId,
    string LanguageCode,
    string Name,
    string? Description,
    string? CultureNotes)
{
    /// <summary>Creates the read model from a Domain translation.</summary>
    /// <param name="translation">The translation to copy.</param>
    public static DestinationTranslationResponse From(DestinationTranslation translation)
        => new(
            translation.DestinationId,
            translation.LanguageCode,
            translation.Name,
            translation.Description,
            translation.CultureNotes);
}
