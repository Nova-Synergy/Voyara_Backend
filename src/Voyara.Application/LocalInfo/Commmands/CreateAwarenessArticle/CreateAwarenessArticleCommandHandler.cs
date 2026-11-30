using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Repositories.LocalInfo;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.LocalInfo.Commands.CreateAwarenessArticle;

public sealed class CreateAwarenessArticleCommandHandler
    : IRequestHandler<CreateAwarenessArticleCommand, Result<Guid>>
{
    private readonly IAwarenessArticleRepository _articleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateAwarenessArticleCommandHandler(
        IAwarenessArticleRepository articleRepository,
        IUnitOfWork unitOfWork)
    {
        _articleRepository = articleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(
        CreateAwarenessArticleCommand request,
        CancellationToken cancellationToken)
    {
        var article = AwarenessArticle.Create(
            request.Title,
            request.Body,
            request.Topic,
            request.Source);

        _articleRepository.Add(article);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return article.Id;
    }
}