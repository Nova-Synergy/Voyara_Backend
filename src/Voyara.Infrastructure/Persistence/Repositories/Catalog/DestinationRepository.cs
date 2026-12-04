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
    /// <param name="context">The database context.</param>
    public DestinationRepository(VoyaraDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<Destination?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
        => WithAggregate(_context.Destinations)
            .Include(destination => destination.City)
                .ThenInclude(city => city.Country)
            .FirstOrDefaultAsync(
                destination => destination.Id == id,
                cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Destination>> SearchAsync(
        DestinationSearchCriteria criteria,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var query = WithSearchData(Filter(criteria))
            .AsNoTracking();

        var orderedQuery = ApplySorting(query, criteria);

        return await orderedQuery
            .Skip(Math.Max(0, skip))
            .Take(Math.Max(1, take))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<int> CountAsync(
        DestinationSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        return Filter(criteria).CountAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Destination>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);

        if (ids.Count == 0)
        {
            return Array.Empty<Destination>();
        }

        return await WithAggregate(
                _context.Destinations
                    .AsNoTracking()
                    .Where(destination => ids.Contains(destination.Id)))
            .Include(destination => destination.City)
                .ThenInclude(city => city.Country)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Add(Destination destination)
    {
        ArgumentNullException.ThrowIfNull(destination);

        _context.Destinations.Add(destination);
    }

    private IQueryable<Destination> Filter(DestinationSearchCriteria criteria)
    {
        var query = _context.Destinations.AsQueryable();

        if (criteria.Status is { } status)
        {
            query = query.Where(destination => destination.Status == status);

            // Published destinations must belong to an active city and country.
            if (status == DestinationStatus.Published)
            {
                query = query.Where(destination =>
                    destination.City.IsActive &&
                    destination.City.Country.IsActive);
            }
        }

        // Destinations without translations cannot be displayed in the public catalog.
        query = query.Where(destination => destination.Translations.Any());

        if (!string.IsNullOrWhiteSpace(criteria.Text))
        {
            var term = criteria.Text.Trim().ToLowerInvariant();

            query = query.Where(destination =>
                destination.Translations.Any(translation =>
                    translation.Name.ToLower().Contains(term) ||
                    (translation.Description != null &&
                     translation.Description.ToLower().Contains(term))));
        }

        if (criteria.CountryId is { } countryId)
        {
            query = query.Where(destination =>
                destination.City.CountryId == countryId);
        }

        if (criteria.CityId is { } cityId)
        {
            query = query.Where(destination =>
                destination.City.Id == cityId);
        }

        if (criteria.CategoryId is { } categoryId)
        {
            query = query.Where(destination =>
                destination.CategoryId == categoryId);
        }

        if (criteria.MinRating is { } minRating)
        {
            query = query.Where(destination =>
                destination.AverageRating >= minRating);
        }

        if (criteria.MaxPrice is { } maxPrice &&
            !string.IsNullOrWhiteSpace(criteria.Currency))
        {
            var currency = criteria.Currency.Trim().ToUpperInvariant();

            query = query.Where(destination =>
                destination.TicketPrices.Any(ticket =>
                    ticket.Price.Amount <= maxPrice &&
                    ticket.Price.Currency == currency));
        }

        return query;
    }

    private static IOrderedQueryable<Destination> ApplySorting(
        IQueryable<Destination> query,
        DestinationSearchCriteria criteria)
    {
        var descending =
            criteria.EffectiveSortDirection == SortDirection.Descending;

        IOrderedQueryable<Destination> orderedQuery;

        switch (criteria.SortBy)
        {
            case DestinationSortBy.Rating:
                orderedQuery = descending
                    ? query.OrderByDescending(destination => destination.AverageRating)
                        .ThenByDescending(destination => destination.ReviewCount)
                    : query.OrderBy(destination => destination.AverageRating)
                        .ThenBy(destination => destination.ReviewCount);
                break;

            case DestinationSortBy.Name:
                var languageCode = criteria.LanguageCode.Trim().ToLowerInvariant();

                orderedQuery = descending
                    ? query.OrderByDescending(destination =>
                        destination.Translations
                            .OrderBy(translation =>
                                translation.LanguageCode == languageCode ? 0 :
                                translation.LanguageCode == DestinationSearchCriteria.DefaultLanguageCode ? 1 : 2)
                            .ThenBy(translation => translation.LanguageCode)
                            .Select(translation => translation.Name)
                            .FirstOrDefault())
                    : query.OrderBy(destination =>
                        destination.Translations
                            .OrderBy(translation =>
                                translation.LanguageCode == languageCode ? 0 :
                                translation.LanguageCode == DestinationSearchCriteria.DefaultLanguageCode ? 1 : 2)
                            .ThenBy(translation => translation.LanguageCode)
                            .Select(translation => translation.Name)
                            .FirstOrDefault());
                break;

            case DestinationSortBy.Newest:
                orderedQuery = descending
                    ? query.OrderByDescending(destination => destination.CreatedAt)
                    : query.OrderBy(destination => destination.CreatedAt);
                break;

            case DestinationSortBy.Popularity:
            default:
                orderedQuery = descending
                    ? query.OrderByDescending(destination => destination.PopularityScore)
                    : query.OrderBy(destination => destination.PopularityScore);
                break;
        }

        // A stable final key prevents destinations from changing pages unpredictably when sort values match.
        return orderedQuery.ThenBy(destination => destination.Id);
    }

    /// <summary>
    /// Loads the data needed by destination search summaries.
    /// </summary>
    private static IQueryable<Destination> WithSearchData(
        IQueryable<Destination> query)
        => query
            .Include(destination => destination.Translations
                .OrderBy(translation => translation.LanguageCode))
            .Include(destination => destination.Images
                .OrderBy(image => image.SortOrder))
            .AsSplitQuery();

    /// <summary>
    /// Loads the complete destination aggregate and its category.
    /// </summary>
    private static IQueryable<Destination> WithAggregate(
        IQueryable<Destination> query)
        => query
            .Include(destination => destination.Category)
            .Include(destination => destination.Translations
                .OrderBy(translation => translation.LanguageCode))
            .Include(destination => destination.Images
                .OrderBy(image => image.SortOrder))
            .Include(destination => destination.OpeningHours)
            .Include(destination => destination.OpeningExceptions)
            .Include(destination => destination.TicketPrices)
            .AsSplitQuery();
}