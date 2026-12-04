using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.LocalInfo;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.LocalInfo.Commands.UpdateAwarenessArticle;

public sealed class UpdateAwarenessArticleCommandHandler
    : IRequestHandler<UpdateAwarenessArticleCommand, Result>
{
    private readonly IAwarenessArticleRepository _articleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateAwarenessArticleCommandHandler(
        IAwarenessArticleRepository articleRepository,
        IUnitOfWork unitOfWork)
    {
        _articleRepository = articleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        UpdateAwarenessArticleCommand request,
        CancellationToken cancellationToken)
    {
        var article = await _articleRepository.GetByIdAsync(request.Id, cancellationToken);
        if (article is null)
        {
            return Result.Failure(
                Error.NotFound(
                    "AwarenessArticle.NotFound",
                    $"Awareness article with ID '{request.Id}' was not found."));
        }

        if (article.Status == ContentStatus.Archived)
        {
            return Result.Failure(
                Error.Conflict(
                    "AwarenessArticle.Archived",
                    "An archived article cannot be modified."));
        }

        article.Update(request.Title, request.Body, request.Topic, request.Source);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}