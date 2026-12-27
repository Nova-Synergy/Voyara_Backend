namespace Voyara.Application.Abstractions;

/// <summary>A point of interest returned by an external map-data provider. Missing details are null.</summary>
public sealed record ExternalPlace(
    string Id,
    string Category,
    double Latitude,
    double Longitude,
    string? Name,
    string? NameEn,
    string? NameAr,
    string? Address,
    string? Phone,
    string? OpeningHours);

/// <summary>Looks up points of interest around a position.</summary>
public interface IPlacesProvider
{
    /// <summary>
    /// Returns places of the requested categories around the position (the area may be slightly larger than
    /// the radius), or null when the provider is unavailable.
    /// </summary>
    Task<IReadOnlyList<ExternalPlace>?> FindAsync(
        double latitude,
        double longitude,
        double radiusKm,
        IReadOnlyCollection<string> categories,
        CancellationToken cancellationToken);
}
