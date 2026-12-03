using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.LocalInfo;
using Voyara.Infrastructure.Persistence;

namespace Voyara.Infrastructure.Persistence.Repositories.LocalInfo;

public sealed class AwarenessArticleRepository : IAwarenessArticleRepository
{
    private readonly VoyaraDbContext _context;

    public AwarenessArticleRepository(VoyaraDbContext context)
    {
        _context = context;
    }

    public Task<AwarenessArticle?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _context.Set<AwarenessArticle>()
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<(IReadOnlyList<AwarenessArticle> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? topic = null,
        ContentStatus? status = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Set<AwarenessArticle>()
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(topic))
        {
            var normalizedTopic = topic.Trim().ToLower();
            query = query.Where(a => a.Topic.ToLower() == normalizedTopic);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(a =>
                a.Title.ToLower().Contains(term) ||
                a.Body.ToLower().Contains(term) ||
                a.Topic.ToLower().Contains(term) ||
                a.Source.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var safePage = Math.Max(1, pageNumber);
        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((safePage - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public void Add(AwarenessArticle article)
    {
        _context.Set<AwarenessArticle>().Add(article);
    }

    public void Remove(AwarenessArticle article)
    {
        _context.Set<AwarenessArticle>().Remove(article);
    }
}