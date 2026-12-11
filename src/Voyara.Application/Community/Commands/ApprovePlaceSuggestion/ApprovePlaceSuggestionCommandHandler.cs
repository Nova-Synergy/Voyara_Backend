using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Repositories.Community;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Community.Commands.ApprovePlaceSuggestion;

public sealed class ApprovePlaceSuggestionCommandHandler
    : IRequestHandler<ApprovePlaceSuggestionCommand, Result>
{
    private readonly IPlaceSuggestionRepository _repository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public ApprovePlaceSuggestionCommandHandler(IPlaceSuggestionRepository repository, ICurrentUser currentUser, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(ApprovePlaceSuggestionCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } adminId)
            return Result.Failure(Error.Unauthorized("PlaceSuggestion.Unauthenticated", "Authentication is required."));

        var suggestion = await _repository.GetByIdAsync(request.SuggestionId, cancellationToken);
        if (suggestion is null)
            return Result.Failure(Error.NotFound("PlaceSuggestion.NotFound", "Place suggestion was not found."));

        var result = suggestion.Approve(adminId, request.Reason);
        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
