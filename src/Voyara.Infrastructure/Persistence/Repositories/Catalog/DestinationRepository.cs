using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;

namespace Voyara.Infrastructure.Persistence.Repositories.Catalog;

/// <summary>EF Core implementation of the destination repository.</summary>
public sealed class DestinationRepository : IDestinationRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the repository.</summary>
    public DestinationRepository(VoyaraDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<Destination?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _context.Destinations
            .Include(d => d.Translations)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<IReadOnlyList<Destination>> SearchAsync(
        string? searchTerm,
        DestinationStatus? status,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
        => SearchAsync(new DestinationSearchCriteria { Text = searchTerm, Status = status }, skip, take, cancellationToken);

    /// <inheritdoc />
    public Task<int> CountAsync(
        string? searchTerm,
        DestinationStatus? status,
        CancellationToken cancellationToken = default)
        => CountAsync(new DestinationSearchCriteria { Text = searchTerm, Status = status }, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Destination>> SearchAsync(
        DestinationSearchCriteria criteria,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Destinations
            .AsNoTracking()
            .Include(d => d.Translations)
            .AsQueryable();

    /// <inheritdoc />
    public void Add(Destination destination)
    {
        _context.Destinations.Add(destination);
    }

    private static IQueryable<Destination> ApplyCriteria(
        IQueryable<Destination> query,
        DestinationSearchCriteria criteria)
    {
        if (criteria.Status is { } status)
        {
            query = query.Where(destination => destination.Status == status);

            // Public visibility rule: a published destination is only listed in an active city of an active country.
            if (status == DestinationStatus.Published)
            {
                query = query.Where(destination => destination.City.IsActive && destination.City.Country.IsActive);
            }
        }

        // A destination without any translation has no displayable name, so it is never listed
        // (publishing requires a translation, this only guards against inconsistent data).
        query = query.Where(destination => destination.Translations.Any());

        var text = criteria.Text?.Trim();
        if (!string.IsNullOrEmpty(text))
        {
            var term = searchTerm.Trim().ToLowerInvariant();
            query = query.Where(d => d.Translations.Any(t =>
                t.Name.ToLower().Contains(term)
                || (t.Description != null && t.Description.ToLower().Contains(term))));
        }

        var results = await query
            .OrderBy(d => d.Translations.Select(t => t.Name).FirstOrDefault())
            .Skip(Math.Max(0, skip))
            .Take(Math.Max(1, take))
            .ToListAsync(cancellationToken);

        // Location and category filters combine with AND (a city outside the requested country yields no results).
        if (criteria.CountryId is { } countryId)
        {
            query = query.Where(destination => destination.City.CountryId == countryId);
        }

        if (criteria.CityId is { } cityId)
        {
            query = query.Where(destination => destination.CityId == cityId);
        }

        if (criteria.CategoryId is { } categoryId)
        {
            query = query.Where(destination => destination.CategoryId == categoryId);
        }

        if (criteria.MinRating is { } minRating)
        {
            query = query.Where(destination => destination.AverageRating >= minRating);
        }

        if (criteria is { MaxPrice: { } maxPrice, Currency: { } currency })
        {
            var term = searchTerm.Trim().ToLowerInvariant();
            query = query.Where(d => d.Translations.Any(t =>
                t.Name.ToLower().Contains(term)
                || (t.Description != null && t.Description.ToLower().Contains(term))));
        }

        return query;
    }
}
