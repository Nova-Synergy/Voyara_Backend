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
    public async Task<IReadOnlyList<Destination>> SearchAsync(
        string? searchTerm,
        DestinationStatus? status,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
        => await WithAggregate(Filter(searchTerm, status))
            .AsNoTracking()
            .OrderByDescending(d => d.PopularityScore)
            .ThenByDescending(d => d.AverageRating)
            .ThenBy(d => d.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<int> CountAsync(
        string? searchTerm,
        DestinationStatus? status,
        CancellationToken cancellationToken = default)
        => Filter(searchTerm, status).CountAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Destination>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var wanted = ids.Distinct().ToList();
        if (wanted.Count == 0)
            return [];

        return await WithAggregate(_context.Destinations.Where(d => wanted.Contains(d.Id)))
            .Include(d => d.City)
                .ThenInclude(c => c.Country)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Add(Destination destination) => _context.Destinations.Add(destination);

    private IQueryable<Destination> Filter(string? searchTerm, DestinationStatus? status)
    {
        IQueryable<Destination> query = _context.Destinations;

        if (status is not null)
            query = query.Where(d => d.Status == status);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            query = query.Where(d => d.Translations.Any(
                t => t.Name.Contains(term) || (t.Description != null && t.Description.Contains(term))));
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
