using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Planning.Services;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Planning.Commands.MoveJourneyItem;

/// <summary>
/// Handles moving and re-sequencing an itinerary stop item within a journey.
/// </summary>
public sealed class MoveJourneyItemCommandHandler : IRequestHandler<MoveJourneyItemCommand, Result>
{
    private readonly IJourneyRepository _journeyRepository;
    private readonly IJourneyAccessAuthorizer _authorizer;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// Initializes a new instance of <see cref="MoveJourneyItemCommandHandler"/>.
    /// </summary>
    public MoveJourneyItemCommandHandler(
        IJourneyRepository journeyRepository,
        IJourneyAccessAuthorizer authorizer,
        IUnitOfWork unitOfWork)
    {
        _journeyRepository = journeyRepository;
        _authorizer = authorizer;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(MoveJourneyItemCommand request, CancellationToken cancellationToken)
    {
        var journey = await _journeyRepository.GetByIdAsync(request.JourneyId, cancellationToken);
        if (journey is null)
        {
            return Result.Failure(Error.NotFound(
                "Journey.NotFound",
                $"Journey '{request.JourneyId}' was not found."));
        }

        var auth = await _authorizer.AuthorizeAsync(journey, allowPublicRead: false, cancellationToken);
        if (auth.IsFailure)
        {
            return auth;
        }

        var moved = journey.MoveItem(request.ItemId, request.TargetDayNumber, request.NewOrder);
        if (!moved)
        {
            return Result.Failure(Error.NotFound(
                "Journey.ItemNotFound",
                $"Item '{request.ItemId}' was not found in journey '{request.JourneyId}'."));
        }

        var validation = journey.Validate();
        if (!validation.IsValid)
        {
            return Result.Failure(Error.Validation(
                "Journey.ValidationFailed",
                string.Join("; ", validation.Errors)));
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
