using MediatR;
using Voyara.Application.DTOs;
using Voyara.Domain.Repositories.LocalInfo;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.LocalInfo.Queries.GetAwarenessArticleById;

public sealed class GetAwarenessArticleByIdQueryHandler
    : IRequestHandler<GetAwarenessArticleByIdQuery, Result<AwarenessArticleResponse>>
{
    private readonly IAwarenessArticleRepository _articleRepository;

    public GetAwarenessArticleByIdQueryHandler(
        IAwarenessArticleRepository articleRepository)
    {
        _articleRepository = articleRepository;
    }

    public async Task<Result<AwarenessArticleResponse>> Handle(
        GetAwarenessArticleByIdQuery request,
        CancellationToken cancellationToken)
    {
        var article = await _articleRepository.GetByIdAsync(request.Id, cancellationToken);
        if (article is null)
        {
            return Result.Failure<AwarenessArticleResponse>(
                Error.NotFound(
                    "AwarenessArticle.NotFound",
                    $"Awareness article with ID '{request.Id}' was not found."));
        }

        return new AwarenessArticleResponse(
            article.Id,
            article.Title,
            article.Body,
            article.Topic,
            article.Source,
            article.Status,
            article.LastReviewedAt,
            article.CreatedAt ?? DateTimeOffset.UtcNow,
            article.UpdatedAt);
    }
}