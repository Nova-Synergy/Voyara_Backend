using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Planning.Services;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Planning.Commands.AddJourneyDay;

public sealed class AddJourneyDayCommandHandler : IRequestHandler<AddJourneyDayCommand, Result<Guid>>
{
    private readonly IJourneyRepository _journeys;
    private readonly IJourneyAccessAuthorizer _authorizer;
    private readonly IUnitOfWork _unitOfWork;

    public AddJourneyDayCommandHandler(IJourneyRepository journeys, IJourneyAccessAuthorizer authorizer, IUnitOfWork unitOfWork)
    {
        _journeys = journeys;
        _authorizer = authorizer;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(AddJourneyDayCommand request, CancellationToken cancellationToken)
    {
        var journey = await _journeys.GetByIdAsync(request.JourneyId, cancellationToken);
        if (journey is null)
            return Result.Failure<Guid>(Error.NotFound("Journey.NotFound", $"Journey '{request.JourneyId}' was not found."));

        var access = await _authorizer.AuthorizeAsync(journey, allowPublicRead: false, cancellationToken);
        if (access.IsFailure) return Result.Failure<Guid>(access.Error);

        try
        {
            var day = journey.AddDay();
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return day.Id;
        }
        catch (InvalidOperationException exception)
        {
            return Result.Failure<Guid>(Error.Validation("Journey.DayLimitReached", exception.Message));
        }
    }
}
