using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Enums;

namespace Voyara.Domain.Repositories.LocalInfo;

public interface IAwarenessArticleRepository
{
    Task<AwarenessArticle?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<AwarenessArticle> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? topic = null,
        ContentStatus? status = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default);

    void Add(AwarenessArticle article);

    void Remove(AwarenessArticle article);
}