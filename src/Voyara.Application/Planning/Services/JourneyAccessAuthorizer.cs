using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.TripAndJourney;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Planning.Services;

/// <summary>
/// Enforces ownership and visibility rules for journey itineraries and derived resources.
/// </summary>
public interface IJourneyAccessAuthorizer
{
    /// <summary>
    /// Verifies that the current user is allowed to access <paramref name="journey"/>.
    /// </summary>
    /// <param name="journey">The journey being accessed.</param>
    /// <param name="allowPublicRead">True for read-only access when the owning trip has <see cref="Visibility.Public"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see cref="Result.Success()"/> if permitted; otherwise an <see cref="ErrorType.Unauthorized"/> failure.</returns>
    Task<Result> AuthorizeAsync(Journey journey, bool allowPublicRead = false, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class JourneyAccessAuthorizer : IJourneyAccessAuthorizer
{
    private readonly ITripRepository _tripRepository;
    private readonly ICurrentUser _currentUser;

    /// <summary>Creates the authorizer.</summary>
    public JourneyAccessAuthorizer(ITripRepository tripRepository, ICurrentUser currentUser)
    {
        _tripRepository = tripRepository;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<Result> AuthorizeAsync(
        Journey journey,
        bool allowPublicRead = false,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId is not { } userId)
        {
            return Result.Failure(Error.Unauthorized(
                "Identity.Unauthenticated",
                "User must be authenticated to access this journey."));
        }

        if (_currentUser.IsInRole("Admin"))
        {
            return Result.Success();
        }

        var trip = journey.TripId.HasValue
            ? await _tripRepository.GetByIdAsync(journey.TripId.Value, cancellationToken)
            : await _tripRepository.GetByJourneyIdAsync(journey.Id, cancellationToken);

        if (trip is not null)
        {
            if (trip.UserId == userId)
            {
                return Result.Success();
            }

            if (allowPublicRead && trip.Visibility == Visibility.Public)
            {
                return Result.Success();
            }

            return Result.Failure(Error.Unauthorized(
                "Journey.Forbidden",
                "You do not have permission to access this journey."));
        }

        if (journey.UserId.HasValue && journey.UserId.Value == userId)
        {
            return Result.Success();
        }

        return Result.Failure(Error.Unauthorized(
            "Journey.Forbidden",
            "You do not have permission to access this journey."));
    }
}
