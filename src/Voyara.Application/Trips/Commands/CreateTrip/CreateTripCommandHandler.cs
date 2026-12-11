using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.TripAndJourney;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Trips.Commands.CreateTrip;

/// <summary>
/// Handles creating a new trip aggregate, linking an optional journey, and persisting changes.
/// </summary>
public sealed class CreateTripCommandHandler : IRequestHandler<CreateTripCommand, Result<Guid>>
{
    private readonly ITripRepository _tripRepository;
    private readonly IJourneyRepository _journeyRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of <see cref="CreateTripCommandHandler"/>.
    /// </summary>
    public CreateTripCommandHandler(
        ITripRepository tripRepository,
        IJourneyRepository journeyRepository,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _tripRepository = tripRepository;
        _journeyRepository = journeyRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreateTripCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userId)
        {
            return Result.Failure<Guid>(Error.Unauthorized(
                "Identity.Unauthenticated",
                "User must be authenticated to create a trip."));
        }

        Journey? linkedJourney = null;
        if (request.JourneyId.HasValue)
        {
            linkedJourney = await _journeyRepository.GetByIdAsync(request.JourneyId.Value, cancellationToken);
            if (linkedJourney is null)
            {
                return Result.Failure<Guid>(Error.NotFound(
                    "Journey.NotFound",
                    $"Journey '{request.JourneyId.Value}' was not found."));
            }

            if (linkedJourney.UserId.HasValue && linkedJourney.UserId.Value != userId && !_currentUser.IsInRole("Admin"))
            {
                return Result.Failure<Guid>(Error.Unauthorized(
                    "Journey.Forbidden",
                    "You do not have permission to attach this journey."));
            }

            var existingTrip = await _tripRepository.GetByJourneyIdAsync(linkedJourney.Id, cancellationToken);
            if (existingTrip is not null && existingTrip.UserId != userId && !_currentUser.IsInRole("Admin"))
            {
                return Result.Failure<Guid>(Error.Unauthorized(
                    "Journey.Forbidden",
                    "You do not have permission to attach this journey."));
            }
        }

        var trip = Trip.Create(
            userId,
            request.Title,
            request.StartDate,
            request.EndDate,
            request.Visibility);

        if (linkedJourney is not null)
        {
            trip.AttachJourney(linkedJourney.Id);
            linkedJourney.AttachToTrip(trip.Id);
            if (!linkedJourney.UserId.HasValue)
            {
                linkedJourney.AssignOwner(userId);
            }
        }

        _tripRepository.Add(trip);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return trip.Id;
    }
}
