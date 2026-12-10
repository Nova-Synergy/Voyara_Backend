using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Authorization;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.Community;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.Community;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Community.Commands.CreateReview;

/// <summary>
/// Handles the <see cref="CreateReviewCommand"/>, creating a new review for an existing destination.
/// </summary>
/// <remarks>
/// <para>
/// Requires authorization; if the current user is not authenticated, returns an unauthorized result.
/// </para>
/// <para>
/// Verifies that the target <see cref="Destination"/> exists and is published,
/// returning a not-found result otherwise.
/// </para>
/// <para>
/// Uses <see cref="Review.Create"/> to validate the review data and then persists it via the <see cref="IReviewRepository"/>.
/// </para>
/// <para>
/// Commits changes to the database via <see cref="IUnitOfWork"/> and returns the created review's <see cref="Guid"/> identifier wrapped in a successful <see cref="Result{TValue}"/>.
/// </para>
/// </remarks>
[AuthorizeRequest(Roles.Tourist)]
public sealed class CreateReviewCommandHandler
    : IRequestHandler<CreateReviewCommand, Result<Guid>>
{
    private readonly IReviewRepository _repository;
    private readonly IDestinationRepository _destinationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateReviewCommandHandler"/> class.
    /// </summary>
    /// <param name="repository">The repository used to persist review entities.</param>
    /// <param name="destinationRepository">The repository used to verify destination existence and availability.</param>
    /// <param name="unitOfWork">The unit of work used to commit changes to the database.</param>
    /// <param name="currentUser">The service providing information about the currently authenticated user.</param>
    public CreateReviewCommandHandler(
        IReviewRepository repository,
        IDestinationRepository destinationRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _destinationRepository = destinationRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Processes the <see cref="CreateReviewCommand"/> to create and persist a new review for an existing destination.
    /// </summary>
    /// <param name="request">The command containing the review details and target destination identifier.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    /// A <see cref="Result{TValue}"/> containing the created <see cref="Review"/> identifier on success;
    /// otherwise, a failure result with an unauthorized, not-found, or domain validation error.
    /// </returns>
    public async Task<Result<Guid>> Handle(
        CreateReviewCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid userId)
        {
            return Result.Failure<Guid>(
                Error.Unauthorized(
                    "Review.Unauthenticated",
                    "Authentication is required."));
        }

        // Ensure the destination exists and is published.
        var destination = await _destinationRepository.GetByIdAsync(
            request.DestinationId,
            cancellationToken);

        if (destination is null || destination.Status != DestinationStatus.Published)
        {
            return Result.Failure<Guid>(
                Error.NotFound(
                    "Destination.NotFound",
                    "The destination does not exist or is no longer available."));
        }

        var result = Review.Create(
            userId,
            request.DestinationId,
            request.Rating,
            request.Text,
            request.VisitDate);

        if (result.IsFailure)
        {
            return Result.Failure<Guid>(result.Error);
        }

        _repository.Add(result.Value);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(result.Value.Id);
    }
}