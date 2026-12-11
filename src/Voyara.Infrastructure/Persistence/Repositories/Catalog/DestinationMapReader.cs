using Microsoft.EntityFrameworkCore;
using Voyara.Application.Abstractions;
using Voyara.Domain.Enums;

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
            .Where(d => d.Status == DestinationStatus.Published
                        && d.Location.Latitude >= bounds.MinLatitude
                        && d.Location.Latitude <= bounds.MaxLatitude);

        query = bounds.MinLongitude <= bounds.MaxLongitude
            ? query.Where(d => d.Location.Longitude >= bounds.MinLongitude && d.Location.Longitude <= bounds.MaxLongitude)
            : query.Where(d => d.Location.Longitude >= bounds.MinLongitude || d.Location.Longitude <= bounds.MaxLongitude);

        if (filter.CategoryId is { } categoryId)
            query = query.Where(d => d.CategoryId == categoryId);

        if (filter.CityId is { } cityId)
            query = query.Where(d => d.CityId == cityId);

        if (filter.MinRating is { } minRating)
            query = query.Where(d => d.AverageRating >= minRating);

        var rows = await Project(query
                .OrderByDescending(d => d.PopularityScore)
                .ThenBy(d => d.Id)
                .Take(maxResults))
            .ToListAsync(cancellationToken);

        return rows.Select(ToReadModel).ToList();
    }

    private static IQueryable<Row> Project(IQueryable<Domain.Entities.Catalog.Destination> query)
        => query.Select(d => new Row(
            d.Id,
            d.Location.Latitude,
            d.Location.Longitude,
            d.CityId,
            d.CategoryId,
            d.AverageRating,
            d.ReviewCount,
            d.PopularityScore,
            d.Images.Where(i => i.IsCover).Select(i => i.Url).FirstOrDefault(),
            d.Translations.Select(t => new MapDestinationName(t.LanguageCode, t.Name)).ToList()));

    private static MapDestinationReadModel ToReadModel(Row r)
        => new(r.Id, r.Latitude, r.Longitude, r.CityId, r.CategoryId, r.AverageRating, r.ReviewCount,
            r.PopularityScore, r.CoverImageUrl, r.Names);

    private sealed record Row(
        Guid Id,
        double Latitude,
        double Longitude,
        Guid CityId,
        Guid CategoryId,
        double AverageRating,
        int ReviewCount,
        int PopularityScore,
        string? CoverImageUrl,
        List<MapDestinationName> Names);
}
