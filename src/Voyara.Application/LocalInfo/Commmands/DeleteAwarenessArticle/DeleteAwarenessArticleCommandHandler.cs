using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Repositories.LocalInfo;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.LocalInfo.Commands.DeleteAwarenessArticle;

public sealed class DeleteAwarenessArticleCommandHandler
    : IRequestHandler<DeleteAwarenessArticleCommand, Result>
{
    private readonly IAwarenessArticleRepository _articleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteAwarenessArticleCommandHandler(
        IAwarenessArticleRepository articleRepository,
        IUnitOfWork unitOfWork)
    {
        _articleRepository = articleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        DeleteAwarenessArticleCommand request,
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

        _articleRepository.Remove(article);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}