using Microsoft.EntityFrameworkCore;
using Voyara.Application.Abstractions;
using Voyara.Domain.Enums;
using Voyara.Domain.ValueObjects;

namespace Voyara.Infrastructure.Persistence.Repositories.Catalog;

/// <summary>EF Core implementation of the read-only map access to published destinations.</summary>
public sealed class DestinationMapReader : IDestinationMapReader
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the reader.</summary>
    public DestinationMapReader(VoyaraDbContext context) => _context = context;

    /// <inheritdoc />
    public async Task<MapDestinationReadModel?> GetPublishedByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var rows = await Project(_context.Destinations
                .AsNoTracking()
                .Where(d => d.Id == id && d.Status == DestinationStatus.Published))
            .ToListAsync(cancellationToken);

        return rows.Count == 0 ? null : ToReadModel(rows[0]);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<MapDestinationReadModel>> GetInBoundsAsync(
        MapBounds bounds,
        MapDestinationFilter filter,
        int maxResults,
        CancellationToken cancellationToken)
    {
        var query = _context.Destinations
            .AsNoTracking()
            .Where(d => d.Status == DestinationStatus.Published);

        if (filter.CategoryId is { } categoryId)
            query = query.Where(d => d.CategoryId == categoryId);

        if (filter.CityId is { } cityId)
            query = query.Where(d => d.CityId == cityId);

        if (filter.MinRating is { } minRating)
            query = query.Where(d => d.AverageRating >= minRating);

        // Location is stored as a geography point through a value converter, so EF Core cannot translate
        // Location.Latitude or Location.Longitude into SQL. The bounds are applied here on a light projection,
        // and the details are then loaded only for the destinations that match.
        var candidates = await query
            .Select(d => new { d.Id, d.Location, d.PopularityScore })
            .ToListAsync(cancellationToken);

        var ids = candidates
            .Where(c => IsInside(bounds, c.Location))
            .OrderByDescending(c => c.PopularityScore)
            .ThenBy(c => c.Id)
            .Take(maxResults)
            .Select(c => c.Id)
            .ToList();

        if (ids.Count == 0)
            return [];

        var rows = await Project(_context.Destinations.AsNoTracking().Where(d => ids.Contains(d.Id)))
            .ToListAsync(cancellationToken);

        return rows
            .OrderByDescending(r => r.PopularityScore)
            .ThenBy(r => r.Id)
            .Select(ToReadModel)
            .ToList();
    }

    private static bool IsInside(MapBounds bounds, GeoPoint location)
    {
        if (location.Latitude < bounds.MinLatitude || location.Latitude > bounds.MaxLatitude)
            return false;

        // A box whose minimum longitude is greater than its maximum crosses the antimeridian.
        return bounds.MinLongitude <= bounds.MaxLongitude
            ? location.Longitude >= bounds.MinLongitude && location.Longitude <= bounds.MaxLongitude
            : location.Longitude >= bounds.MinLongitude || location.Longitude <= bounds.MaxLongitude;
    }

    private static IQueryable<Row> Project(IQueryable<Domain.Entities.Catalog.Destination> query)
        => query.Select(d => new Row(
            d.Id,
            d.Location,
            d.CityId,
            d.CategoryId,
            d.AverageRating,
            d.ReviewCount,
            d.PopularityScore,
            d.Images.Where(i => i.IsCover).Select(i => i.Url).FirstOrDefault(),
            d.Translations.Select(t => new MapDestinationName(t.LanguageCode, t.Name)).ToList()));

    private static MapDestinationReadModel ToReadModel(Row r)
        => new(r.Id, r.Location.Latitude, r.Location.Longitude, r.CityId, r.CategoryId, r.AverageRating, r.ReviewCount,
            r.PopularityScore, r.CoverImageUrl, r.Names);

    private sealed record Row(
        Guid Id,
        GeoPoint Location,
        Guid CityId,
        Guid CategoryId,
        double AverageRating,
        int ReviewCount,
        int PopularityScore,
        string? CoverImageUrl,
        List<MapDestinationName> Names);
}
