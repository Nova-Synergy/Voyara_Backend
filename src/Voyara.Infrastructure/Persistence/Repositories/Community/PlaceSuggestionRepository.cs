
using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Community;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Community;

namespace Voyara.Infrastructure.Persistence.Repositories.Community;

/// <summary>
/// EF Core implementation of the place-suggestion repository.
/// </summary>
public sealed class PlaceSuggestionRepository
    : IPlaceSuggestionRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceSuggestionRepository"/> class.
    /// </summary>
    /// <param name="context">The database context used for community persistence.</param>
    public PlaceSuggestionRepository(VoyaraDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<PlaceSuggestion?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _context.PlaceSuggestions
            .Include(suggestion => suggestion.Photos)
            .FirstOrDefaultAsync(
                suggestion => suggestion.Id == id && !suggestion.IsDeleted,
                cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PlaceSuggestion>> GetByUserAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await _context.PlaceSuggestions
            .AsNoTracking()
            .Include(suggestion => suggestion.Photos)
            .Where(suggestion => suggestion.UserId == userId && !suggestion.IsDeleted)
            .OrderByDescending(suggestion => suggestion.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<int> CountByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.PlaceSuggestions
            .CountAsync(
                suggestion => suggestion.UserId == userId && !suggestion.IsDeleted,
                cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PlaceSuggestion>> SearchAsync(
        SuggestionStatus? status,
        string? search,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        var query = _context.PlaceSuggestions
            .AsNoTracking()
            .Include(suggestion => suggestion.Photos)
            .Where(suggestion => !suggestion.IsDeleted);

        if (status.HasValue)
            query = query.Where(suggestion => suggestion.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(suggestion => suggestion.Name.ToLower().Contains(term) ||
                suggestion.Description.ToLower().Contains(term) || suggestion.Reason.ToLower().Contains(term));
        }

        return await query
            .OrderBy(suggestion => suggestion.CreatedAt)
            .ThenBy(suggestion => suggestion.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<int> CountAsync(
        SuggestionStatus? status,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _context.PlaceSuggestions.Where(suggestion => !suggestion.IsDeleted);
        if (status.HasValue)
            query = query.Where(suggestion => suggestion.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(suggestion => suggestion.Name.ToLower().Contains(term) ||
                suggestion.Description.ToLower().Contains(term) || suggestion.Reason.ToLower().Contains(term));
        }

        return query.CountAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PlaceSuggestion>> GetByStatusAsync(
        SuggestionStatus status,
        CancellationToken cancellationToken = default)
    {
        return await _context.PlaceSuggestions
            .AsNoTracking()
            .Include(suggestion => suggestion.Photos)
            .Where(suggestion => suggestion.Status == status && !suggestion.IsDeleted)
            .OrderBy(suggestion => suggestion.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Add(PlaceSuggestion suggestion)
    {
        _context.PlaceSuggestions.Add(suggestion);
    }
}
