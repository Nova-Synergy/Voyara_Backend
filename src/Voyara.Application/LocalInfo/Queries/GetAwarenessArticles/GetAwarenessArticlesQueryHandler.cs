using MediatR;
using Voyara.Application.DTOs;
using Voyara.Domain.Repositories.LocalInfo;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.LocalInfo.Queries.GetAwarenessArticles;

public sealed class GetAwarenessArticlesQueryHandler
    : IRequestHandler<GetAwarenessArticlesQuery, Result<PagedResult<AwarenessArticleResponse>>>
{
    private readonly IAwarenessArticleRepository _articleRepository;

    public GetAwarenessArticlesQueryHandler(
        IAwarenessArticleRepository articleRepository)
    {
        _articleRepository = articleRepository;
    }

    public async Task<Result<PagedResult<AwarenessArticleResponse>>> Handle(
        GetAwarenessArticlesQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (items, totalCount) = await _articleRepository.GetPagedAsync(
            page,
            pageSize,
            request.Topic,
            request.Status,
            request.SearchTerm,
            cancellationToken);

        var responses = items
            .Select(article => new AwarenessArticleResponse(
                article.Id,
                article.Title,
                article.Body,
                article.Topic,
                article.Source,
                article.Status,
                article.LastReviewedAt,
                article.CreatedAt ?? DateTimeOffset.UtcNow,
                article.UpdatedAt))
            .ToList();

        return new PagedResult<AwarenessArticleResponse>(
            responses,
            totalCount,
            page,
            pageSize);
    }
}