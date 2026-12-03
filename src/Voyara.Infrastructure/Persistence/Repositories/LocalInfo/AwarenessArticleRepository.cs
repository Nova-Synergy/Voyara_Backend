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
