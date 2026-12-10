namespace Voyara.Application.DTOs;

/// <summary>Read model of a destination returned by catalog queries.</summary>
/// <param name="Id">Identifier of the destination.</param>
/// <param name="Name">Name in the selected language.</param>
/// <param name="Description">Description in the selected language.</param>
/// <param name="Latitude">Latitude of the location.</param>
/// <param name="Longitude">Longitude of the location.</param>
/// <param name="Status">Lifecycle status.</param>
/// <param name="CultureNotes">Cultural tips in the selected language.</param>
/// <param name="LanguageCode">Language actually used for the texts, which may be a fallback.</param>
public sealed record DestinationResponse(
    Guid Id,
    string Name,
    string? Description,
    double Latitude,
    double Longitude,
    string Status,
    string? CultureNotes = null,
    string? LanguageCode = null);
