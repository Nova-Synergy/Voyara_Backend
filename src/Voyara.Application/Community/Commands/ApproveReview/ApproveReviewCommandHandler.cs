using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.Community;
using Voyara.Domain.Repositories.Community;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Community.Commands.ApproveReview;

/// <summary>Handles review approval by an administrator.</summary>
public sealed class ApproveReviewCommandHandler
    : IRequestHandler<ApproveReviewCommand, Result>
{
    private readonly IReviewRepository _reviews;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public ApproveReviewCommandHandler(
        IReviewRepository reviews,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _reviews = reviews;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        ApproveReviewCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } adminId)
        {
            return Result.Failure(
                Error.Unauthorized(
                    "Review.Unauthenticated",
                    "Authentication is required."));
        }

        var review = await _reviews.GetByIdAsync(
            request.ReviewId,
            cancellationToken);

        if (review is null)
        {
            return Result.Failure(
                Error.NotFound(
                    "Review.NotFound",
                    "The review was not found."));
        }

        var approveResult = review.Approve(adminId);

        if (approveResult.IsFailure)
        {
            return approveResult;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
