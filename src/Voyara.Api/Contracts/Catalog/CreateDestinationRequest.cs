namespace Voyara.Api.Contracts.Catalog;

/// <summary>Request body for creating a destination.</summary>
public sealed record CreateDestinationRequest(
    Guid CityId,
    Guid CategoryId,
    int EstimatedVisitMinutes,
    string LanguageCode,
    string Name,
    string? Description,
    string? CultureNotes,
    double Latitude,
    double Longitude);
