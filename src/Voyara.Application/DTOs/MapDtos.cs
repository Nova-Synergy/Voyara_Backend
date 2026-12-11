namespace Voyara.Application.DTOs;

/// <summary>Coordinates of one destination.</summary>
public sealed record DestinationCoordinatesResponse(
    Guid Id,
    string Name,
    double Latitude,
    double Longitude,
    Guid CityId,
    Guid CategoryId);

/// <summary>A destination marker on the map.</summary>
public sealed record MapDestinationResponse(
    Guid Id,
    string Name,
    double Latitude,
    double Longitude,
    Guid CityId,
    Guid CategoryId,
    double AverageRating,
    int ReviewCount,
    int PopularityScore,
    string? CoverImageUrl,
    double? DistanceKm);

/// <summary>Markers inside a viewport or radius. <see cref="IsTruncated"/> is true when more matches exist than were returned.</summary>
public sealed record MapDestinationsResponse(IReadOnlyList<MapDestinationResponse> Items, int Count, bool IsTruncated);
