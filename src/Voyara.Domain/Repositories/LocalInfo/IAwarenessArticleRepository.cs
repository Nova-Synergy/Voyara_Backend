using Voyara.Domain.Entities.LocalInfo;

namespace Voyara.Domain.Repositories.LocalInfo;

/// <summary>Read access to awareness articles.</summary>
public interface IAwarenessArticleRepository
{
    /// <summary>Lists published articles, most recently reviewed first.</summary>
    /// <param name="topic">Topic to keep (case-insensitive); null or blank keeps every topic.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    Task<IReadOnlyList<AwarenessArticle>> ListPublishedAsync(
        string? topic,
        CancellationToken cancellationToken = default);
}
