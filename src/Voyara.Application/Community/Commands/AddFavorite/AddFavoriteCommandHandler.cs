using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Authorization;
using Voyara.Domain.Entities.Community;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.Community;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Community.Commands.AddFavorite;

/// <summary>
/// Handles adding a destination to the authenticated user's favorites,
/// restoring a previously soft-deleted favorite if one exists.
/// </summary>
public sealed class AddFavoriteCommandHandler
    : IRequestHandler<AddFavoriteCommand, Result<Guid>>
{
    private readonly IFavoriteRepository _favoriteRepository;
    private readonly IDestinationRepository _destinationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new instance of the <see cref="AddFavoriteCommandHandler"/> class.
    /// </summary>
    /// <param name="favoriteRepository">The repository used to query and persist favorite entities.</param>
    /// <param name="destinationRepository">The repository used to verify destination existence.</param>
    /// <param name="unitOfWork">The unit of work used to commit changes to the database.</param>
    /// <param name="currentUser">The service providing information about the currently authenticated user.</param>
    public AddFavoriteCommandHandler(
        IFavoriteRepository favoriteRepository,
        IDestinationRepository destinationRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _favoriteRepository = favoriteRepository;
        _destinationRepository = destinationRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Processes the <see cref="AddFavoriteCommand"/> to create or restore a user's favorite destination.
    /// </summary>
    /// <param name="request">The command containing the target destination identifier.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    /// A <see cref="Result{TValue}"/> containing the identifier of the created or restored <see cref="Favorite"/> on success;
    /// otherwise, a failure result with an unauthorized, not-found, conflict, or domain validation error.
    /// </returns>
    public async Task<Result<Guid>> Handle(
        AddFavoriteCommand request,
        CancellationToken cancellationToken)
    {
        // The user must be authenticated.
        if (_currentUser.UserId is not Guid userId)
        {
            return Result.Failure<Guid>(
                Error.Unauthorized(
                    "User.Unauthorized",
                    "The current user is not authenticated."));
        }

        // A favorite cannot reference a destination that does not exist.
        var destination = await _destinationRepository.GetByIdAsync(
            request.DestinationId,
            cancellationToken);

        if (destination is null)
        {
            return Result.Failure<Guid>(
                Error.NotFound(
                    "Destination.NotFound",
                    "The requested destination was not found."));
        }

        // Check whether this user already has a favorite for this destination.
        var existingFavorite =
            await _favoriteRepository.GetByUserAndDestinationAsync(
                userId,
                request.DestinationId,
                cancellationToken);

        if (existingFavorite is not null)
        {
            // An active favorite must not be added twice.
            if (!existingFavorite.IsDeleted)
            {
                return Result.Failure<Guid>(
                    Error.Conflict(
                        "Favorite.AlreadyExists",
                        "This destination is already in your favorites."));
            }

            // Restore the existing favorite instead of creating a duplicate.
            var restoreResult = existingFavorite.Restore();

            if (restoreResult.IsFailure)
            {
                return Result.Failure<Guid>(restoreResult.Error);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success(existingFavorite.Id);
        }

        // Create a new favorite.
        var favorite = Favorite.Create(
            userId,
            request.DestinationId);

        if (favorite.IsFailure)
        {
            return Result.Failure<Guid>(favorite.Error);
        }

        _favoriteRepository.Add(favorite.Value);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(favorite.Value.Id);
    }
}
