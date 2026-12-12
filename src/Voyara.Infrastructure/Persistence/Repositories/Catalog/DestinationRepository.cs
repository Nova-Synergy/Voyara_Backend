
using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Infrastructure.Persistence;

namespace Voyara.Infrastructure.Persistence.Repositories.Catalog;

/// <summary>
/// EF Core implementation of <see cref="IDestinationRepository"/>.
/// </summary>
public sealed class DestinationRepository : IDestinationRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>
    /// Creates the repository.
    /// </summary>
    public DestinationRepository(VoyaraDbContext context)
        => _context = context;

    /// <inheritdoc />
    public Task<Destination?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
        => _context.Destinations
            .AsSplitQuery()
            // City and Country are needed by the visibility check in GetDestinationByIdQueryHandler
            // (destination.City.IsActive / City.Country.IsActive). Without them City is null and every
            // "View Details" request ends in a NullReferenceException (HTTP 500).
            .Include(d => d.City)
                .ThenInclude(c => c.Country)
            .Include(d => d.Translations)
            .Include(d => d.Images)
            .Include(d => d.OpeningHours)
            .Include(d => d.OpeningExceptions)
            .Include(d => d.TicketPrices)
            .FirstOrDefaultAsync(
                d => d.Id == id,
                cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Destination>> GetByIdsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await _context.Destinations
            .AsNoTracking()
            .AsSplitQuery()
            .Include(d => d.Category)
            .Include(d => d.City)
                .ThenInclude(c => c.Country)
            .Include(d => d.Translations)
            .Include(d => d.Images)
            .Include(d => d.OpeningHours)
            .Include(d => d.OpeningExceptions)
            .Include(d => d.TicketPrices)
            .Where(d => ids.Contains(d.Id))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Destination>> SearchAsync(
        string? searchTerm,
        DestinationStatus? status,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        var query = BuildSearchQuery(searchTerm, status);

        return await query
            .Include(d => d.Translations)
            .OrderByDescending(d => d.PopularityScore)
            .ThenBy(d => d.Id)
            .Skip(Math.Max(0, skip))
            .Take(Math.Max(1, take))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Destination>> SearchAsync(
        DestinationSearchCriteria criteria,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var query = ApplyOrdering(
            BuildCriteriaQuery(criteria),
            criteria);

        return await query
            .AsSplitQuery()
            .Include(d => d.Translations)
            .Include(d => d.Images)
            .Skip(Math.Max(0, skip))
            .Take(Math.Max(1, take))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Add(Destination destination)
    {
        ArgumentNullException.ThrowIfNull(destination);

        _context.Destinations.Add(destination);
    }

    /// <inheritdoc />
    public Task<int> CountAsync(
        string? searchTerm,
        DestinationStatus? status,
        CancellationToken cancellationToken = default)
        => BuildSearchQuery(searchTerm, status)
            .CountAsync(cancellationToken);

    /// <inheritdoc />
    public Task<int> CountAsync(
        DestinationSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        return BuildCriteriaQuery(criteria)
            .CountAsync(cancellationToken);
    }

    private IQueryable<Destination> BuildSearchQuery(
        string? searchTerm,
        DestinationStatus? status)
    {
        var query = _context.Destinations.AsNoTracking();

        if (status is not null)
        {
            query = query.Where(d => d.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();

            query = query.Where(d => d.Translations.Any(t =>
                t.Name.Contains(term)
                || (t.Description != null
                    && t.Description.Contains(term))));
        }

        return query;
    }

    private IQueryable<Destination> BuildCriteriaQuery(
        DestinationSearchCriteria criteria)
    {
        var query = _context.Destinations.AsNoTracking();

        if (criteria.Status is not null)
        {
            query = query.Where(d => d.Status == criteria.Status);

            if (criteria.Status == DestinationStatus.Published)
            {
                query = query.Where(d =>
                    d.City.IsActive &&
                    d.City.Country.IsActive);
            }
        }

        if (!string.IsNullOrWhiteSpace(criteria.Text))
        {
            var term = criteria.Text.Trim();

            query = query.Where(d => d.Translations.Any(t =>
                t.Name.Contains(term)
                || (t.Description != null
                    && t.Description.Contains(term))));
        }

        if (criteria.CountryId.HasValue)
        {
            query = query.Where(d =>
                d.City.CountryId == criteria.CountryId.Value);
        }

        if (criteria.CityId.HasValue)
        {
            query = query.Where(d =>
                d.CityId == criteria.CityId.Value);
        }

        if (criteria.CategoryId.HasValue)
        {
            query = query.Where(d =>
                d.CategoryId == criteria.CategoryId.Value);
        }

        if (criteria.MinRating.HasValue)
        {
            query = query.Where(d =>
                d.AverageRating >= criteria.MinRating.Value);
        }

        if (criteria.MaxPrice.HasValue &&
            !string.IsNullOrWhiteSpace(criteria.Currency))
        {
            var currency = criteria.Currency.Trim().ToUpperInvariant();
            var maxPrice = criteria.MaxPrice.Value;

            query = query.Where(d => d.TicketPrices.Any(p =>
                p.Price.Currency == currency &&
                p.Price.Amount <= maxPrice));
        }

        return query;
    }

    private static IQueryable<Destination> ApplyOrdering(
        IQueryable<Destination> query,
        DestinationSearchCriteria criteria)
    {
        var descending =
            criteria.EffectiveSortDirection == SortDirection.Descending;

        return criteria.SortBy switch
        {
            DestinationSortBy.Rating => descending
                ? query.OrderByDescending(d => d.AverageRating)
                    .ThenByDescending(d => d.ReviewCount)
                    .ThenBy(d => d.Id)
                : query.OrderBy(d => d.AverageRating)
                    .ThenBy(d => d.ReviewCount)
                    .ThenBy(d => d.Id),

            DestinationSortBy.Newest => descending
                ? query.OrderByDescending(d => d.CreatedAt)
                    .ThenBy(d => d.Id)
                : query.OrderBy(d => d.CreatedAt)
                    .ThenBy(d => d.Id),

            DestinationSortBy.Name => descending
                ? query.OrderByDescending(d =>
                        d.Translations
                            .Where(t => t.LanguageCode == criteria.LanguageCode)
                            .Select(t => t.Name)
                            .FirstOrDefault()
                        ?? d.Translations
                            .Where(t => t.LanguageCode ==
                                DestinationSearchCriteria.DefaultLanguageCode)
                            .Select(t => t.Name)
                            .FirstOrDefault()
                        ?? d.Translations
                            .OrderBy(t => t.LanguageCode)
                            .Select(t => t.Name)
                            .FirstOrDefault())
                    .ThenBy(d => d.Id)
                : query.OrderBy(d =>
                        d.Translations
                            .Where(t => t.LanguageCode == criteria.LanguageCode)
                            .Select(t => t.Name)
                            .FirstOrDefault()
                        ?? d.Translations
                            .Where(t => t.LanguageCode ==
                                DestinationSearchCriteria.DefaultLanguageCode)
                            .Select(t => t.Name)
                            .FirstOrDefault()
                        ?? d.Translations
                            .OrderBy(t => t.LanguageCode)
                            .Select(t => t.Name)
                            .FirstOrDefault())
                    .ThenBy(d => d.Id),

            _ => descending
                ? query.OrderByDescending(d => d.PopularityScore)
                    .ThenBy(d => d.Id)
                : query.OrderBy(d => d.PopularityScore)
                    .ThenBy(d => d.Id)
        };
    }
}
