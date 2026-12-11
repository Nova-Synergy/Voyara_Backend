namespace Voyara.Application.Abstractions;

/// <summary>A rectangular map viewport. When <see cref="MinLongitude"/> is greater than <see cref="MaxLongitude"/> the box crosses the antimeridian.</summary>
public sealed record MapBounds(double MinLatitude, double MinLongitude, double MaxLatitude, double MaxLongitude);

/// <summary>Optional filters applied to published destinations on the map.</summary>
public sealed record MapDestinationFilter(Guid? CategoryId, Guid? CityId, double? MinRating);

/// <summary>Flat projection of a published destination used by the map queries.</summary>
public sealed record MapDestinationReadModel(
    Guid Id,
    double Latitude,
    double Longitude,
    Guid CityId,
    Guid CategoryId,
    double AverageRating,
    int ReviewCount,
    int PopularityScore,
    string? CoverImageUrl,
    IReadOnlyList<MapDestinationName> Names);

/// <summary>A destination name in one language.</summary>
public sealed record MapDestinationName(string LanguageCode, string Name);

/// <summary>Read-only access to published destination coordinates for the interactive map.</summary>
public interface IDestinationMapReader
{
    /// <summary>Gets one published destination, or null when it does not exist or is not published.</summary>
    Task<MapDestinationReadModel?> GetPublishedByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Gets published destinations inside the bounds, most popular first, at most <paramref name="maxResults"/>.</summary>
    Task<IReadOnlyList<MapDestinationReadModel>> GetInBoundsAsync(
        MapBounds bounds,
        MapDestinationFilter filter,
        int maxResults,
        CancellationToken cancellationToken);
}
