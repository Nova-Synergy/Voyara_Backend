using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;
using Voyara.Domain.Enums;

namespace Voyara.Application.LocalInfo.Queries.GetAwarenessArticles;

public sealed record GetAwarenessArticlesQuery(
    int Page = 0,
    int PageSize = 20,
    string? Topic = null,
    ContentStatus? Status = null,
    string? SearchTerm = null) : IQuery<PagedResult<AwarenessArticleResponse>>;