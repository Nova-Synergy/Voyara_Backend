using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.Domain.Repositories.Catalog;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Planning.Queries.GetMyJourney;

public sealed class GetMyJourneyQueryHandler : IRequestHandler<GetMyJourneyQuery, Result<JourneyResponse?>>
{
    private readonly IJourneyRepository _journeys;
    private readonly ICurrentUser _currentUser;
    private readonly IDestinationRepository _destinations;

    public GetMyJourneyQueryHandler(IJourneyRepository journeys, ICurrentUser currentUser, IDestinationRepository destinations)
    {
        _journeys = journeys;
        _currentUser = currentUser;
        _destinations = destinations;
    }

    public async Task<Result<JourneyResponse?>> Handle(GetMyJourneyQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userId)
            return Result.Failure<JourneyResponse?>(Error.Unauthorized("Identity.Unauthenticated", "User must be authenticated to retrieve a journey."));

        var journey = await _journeys.GetLatestForUserAsync(userId, cancellationToken);
        if (journey is null) return (JourneyResponse?)null;

        var destinationIds = journey.Days.SelectMany(day => day.Items).Select(item => item.DestinationId).Distinct().ToArray();
        var destinations = await _destinations.GetByIdsAsync(destinationIds, cancellationToken);
        var destinationsById = destinations.ToDictionary(destination => destination.Id);
        var days = journey.Days.OrderBy(day => day.DayNumber).Select(day => new JourneyDayResponse(
            day.Id,
            day.DayNumber,
            day.Date,
            day.Items.OrderBy(item => item.SortOrder).Select(item => new JourneyItemResponse(
                item.Id, item.DestinationId, item.CityId, item.SortOrder, item.StartTime, item.EndTime,
                item.Transport.ToString(), item.Visited,
                destinationsById.TryGetValue(item.DestinationId, out var destination) ? destination.Translations.FirstOrDefault()?.Name : null,
                destinationsById.TryGetValue(item.DestinationId, out destination) ? destination.Images.OrderBy(image => image.SortOrder).FirstOrDefault()?.Url : null)).ToList())).ToList();

        return new JourneyResponse(journey.Id, journey.TripId, journey.Title, journey.TotalDays,
            journey.GeneratedByAI, journey.Status.ToString(), days);
    }
}
