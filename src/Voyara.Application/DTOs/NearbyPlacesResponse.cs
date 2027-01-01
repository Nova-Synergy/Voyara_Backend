namespace Voyara.Application.DTOs;

/// <summary>One place near the requested position.</summary>
public sealed record NearbyPlaceDto(
    string Id,
    string Category,
    string? Name,
    string? NameEn,
    string? NameAr,
    double Latitude,
    double Longitude,
    double DistanceKm,
    string? Address,
    string? Phone,
    string? OpeningHours,
    Guid? DestinationId);

/// <summary>
/// Places near a position, nearest first. <paramref name="TruncatedCategories"/> lists categories with more
/// results than returned; <paramref name="LiveDataAvailable"/> is false when the map-data provider failed.
/// </summary>
public sealed record NearbyPlacesResponse(
    IReadOnlyList<NearbyPlaceDto> Items,
    IReadOnlyList<string> TruncatedCategories,
    bool LiveDataAvailable);
