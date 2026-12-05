namespace Voyara.Api.Contracts.Catalog;

/// <summary>Request body of the destination creation endpoint.</summary>
public sealed record CreateDestinationRequest(
    string Name,
    string? Description,
    double Latitude,
    double Longitude,
    Guid CityId,
    Guid CategoryId,
    int EstimatedVisitMinutes = 60);
