using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.LocalInfo;

namespace Voyara.Infrastructure.Persistence.Repositories.LocalInfo;

/// <summary>EF Core implementation of <see cref="IAwarenessArticleRepository"/>.</summary>
public sealed class AwarenessArticleRepository : IAwarenessArticleRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the repository.</summary>
    public AwarenessArticleRepository(VoyaraDbContext context) => _context = context;

    /// <inheritdoc />
    public Task<AwarenessArticle?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _context.AwarenessArticles.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<AwarenessArticle> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? topic,
        ContentStatus? status,
        string? searchTerm,
        CancellationToken cancellationToken = default)
    {
        IQueryable<AwarenessArticle> query = _context.AwarenessArticles.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(topic))
        {
            var normalizedTopic = topic.Trim();
            query = query.Where(a => a.Topic == normalizedTopic);
        }

        if (status is { } articleStatus)
        {
            query = query.Where(a => a.Status == articleStatus);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            // The database collation decides case sensitivity; SQL Server's default is case-insensitive.
            var term = searchTerm.Trim();
            query = query.Where(a => a.Title.Contains(term) || a.Body.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .ThenBy(a => a.Id)
            .Skip((Math.Max(1, page) - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    /// <inheritdoc />
    public void Add(AwarenessArticle article) => _context.AwarenessArticles.Add(article);

    /// <inheritdoc />
    public void Remove(AwarenessArticle article) => _context.AwarenessArticles.Remove(article);

    /// <inheritdoc />
    public async Task<IReadOnlyList<AwarenessArticle>> ListPublishedAsync(
        string? topic,
        CancellationToken cancellationToken = default)
    {
        IQueryable<AwarenessArticle> query = _context.AwarenessArticles
            .AsNoTracking()
            .Where(a => a.Status == ContentStatus.Published);

        if (!string.IsNullOrWhiteSpace(topic))
        {
            // The database collation decides case sensitivity; SQL Server's default is case-insensitive.
            var normalized = topic.Trim();
            query = query.Where(a => a.Topic == normalized);
        }

        return await query
            .OrderByDescending(a => a.LastReviewedAt)
            .ThenBy(a => a.Title)
            .ToListAsync(cancellationToken);
    }
}
