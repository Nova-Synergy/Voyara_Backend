using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;

namespace Voyara.Infrastructure.Persistence.Repositories.Catalog;

/// <summary>EF Core implementation of <see cref="IDestinationRepository"/>.</summary>
public sealed class DestinationRepository : IDestinationRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the repository.</summary>
    /// <param name="context">The database context.</param>
    public DestinationRepository(VoyaraDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<Destination?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => WithAggregate(_context.Destinations)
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
    public async Task<IReadOnlyList<Destination>> SearchAsync(
        DestinationSearchCriteria criteria,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var filtered = Filter(criteria);

        return await WithAggregate(DestinationSearchOrdering.Apply(filtered, criteria))
            .AsNoTracking()
            .Skip(Math.Max(0, skip))
            .Take(Math.Max(1, take))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<int> CountAsync(
        string? searchTerm,
        DestinationStatus? status,
        CancellationToken cancellationToken = default)
        => CountAsync(new DestinationSearchCriteria { Text = searchTerm, Status = status }, cancellationToken);

    /// <inheritdoc />
    public Task<int> CountAsync(DestinationSearchCriteria criteria, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        return Filter(criteria).CountAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Destination>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await WithAggregate(_context.Destinations)
            .AsNoTracking()
            .Include(d => d.City)
                .ThenInclude(c => c.Country)
            .Where(d => ids.Contains(d.Id))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Add(Destination destination) => _context.Destinations.Add(destination);

    /// <summary>Applies every filter of the criteria; sorting and paging are applied by the callers.</summary>
    private IQueryable<Destination> Filter(DestinationSearchCriteria criteria)
    {
        IQueryable<Destination> query = _context.Destinations.AsNoTracking();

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
            var term = text.ToLowerInvariant();
            query = query.Where(destination => destination.Translations.Any(translation =>
                translation.Name.ToLower().Contains(term)
                || (translation.Description != null && translation.Description.ToLower().Contains(term))));
        }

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
            query = query.Where(destination => destination.TicketPrices.Any(ticket =>
                ticket.Price.Currency == currency && ticket.Price.Amount <= maxPrice));
        }

        return query;
    }

    // Translations are ordered so that the "first available translation" fallback is deterministic.
    private static IQueryable<Destination> WithAggregate(IQueryable<Destination> query)
        => query
            .Include(d => d.Category)
            .Include(d => d.Translations.OrderBy(t => t.LanguageCode))
            .Include(d => d.Images.OrderBy(i => i.SortOrder))
            .Include(d => d.OpeningHours)
            .Include(d => d.OpeningExceptions)
            .Include(d => d.TicketPrices)
            .AsSplitQuery();
}
