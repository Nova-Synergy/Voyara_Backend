using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Enums;

namespace Voyara.Domain.Repositories.LocalInfo;

/// <summary>Persistence of <see cref="AwarenessArticle"/> aggregates.</summary>
public interface IAwarenessArticleRepository
{
    /// <summary>Gets a tracked article, or null when it does not exist.</summary>
    /// <param name="id">The article identifier.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<AwarenessArticle?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Gets one page of articles, newest first, for the management listing.</summary>
    /// <param name="page">One-based page number.</param>
    /// <param name="pageSize">Items per page.</param>
    /// <param name="topic">Only articles of this topic.</param>
    /// <param name="status">Only articles in this status.</param>
    /// <param name="searchTerm">Text contained in the title or body.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The page of articles and the total number that match the filters.</returns>
    Task<(IReadOnlyList<AwarenessArticle> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? topic,
        ContentStatus? status,
        string? searchTerm,
        CancellationToken cancellationToken = default);

    /// <summary>Lists the published articles, optionally of one topic, most recently reviewed first.</summary>
    /// <param name="topic">Only articles of this topic; null or blank for all.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    Task<IReadOnlyList<AwarenessArticle>> ListPublishedAsync(
        string? topic,
        CancellationToken cancellationToken = default);

    /// <summary>Starts tracking a new article so it is inserted on the next save.</summary>
    /// <param name="article">The article to add.</param>
    void Add(AwarenessArticle article);

    /// <summary>Marks an article for removal (the audit interceptor turns it into a soft delete).</summary>
    /// <param name="article">The article to remove.</param>
    void Remove(AwarenessArticle article);
}
