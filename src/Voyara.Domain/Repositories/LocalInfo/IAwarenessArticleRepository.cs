using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Enums;

namespace Voyara.Domain.Repositories.LocalInfo;

/// <summary>Persistence and query contract for awareness articles.</summary>
public interface IAwarenessArticleRepository
{
    /// <summary>Gets an awareness article by identifier.</summary>
    Task<AwarenessArticle?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a paged list of awareness articles.</summary>
    Task<(IReadOnlyList<AwarenessArticle> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? topic,
        ContentStatus? status,
        string? searchTerm,
        CancellationToken cancellationToken = default);

    /// <summary>Lists published articles, most recently reviewed first.</summary>
    /// <param name="topic">Topic to keep (case-insensitive); null or blank keeps every topic.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<IReadOnlyList<AwarenessArticle>> ListPublishedAsync(
        string? topic,
        CancellationToken cancellationToken = default);

    /// <summary>Registers a new awareness article for insertion.</summary>
    void Add(AwarenessArticle article);

    /// <summary>Marks an awareness article for deletion.</summary>
    void Remove(AwarenessArticle article);
}
