using MediatR;
using Voyara.Application.DTOs;
using Voyara.Application.OfflineInformation.Services;
using Voyara.Application.Planning.Services;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.OfflineInformation.Queries.GenerateJourneyOfflinePackage;

/// <summary>Handles generation of a package for a journey.</summary>
public sealed class GenerateJourneyOfflinePackageQueryHandler
    : IRequestHandler<GenerateJourneyOfflinePackageQuery, Result<OfflinePackageResponse>>
{
    private readonly IJourneyRepository _journeyRepository;
    private readonly IOfflineContentService _content;
    private readonly IJourneyAccessAuthorizer _authorizer;

    /// <summary>Creates the handler.</summary>
    public GenerateJourneyOfflinePackageQueryHandler(
        IJourneyRepository journeyRepository,
        IOfflineContentService content,
        IJourneyAccessAuthorizer authorizer)
    {
        _journeyRepository = journeyRepository;
        _content = content;
        _authorizer = authorizer;
    }

    /// <inheritdoc />
    public async Task<Result<OfflinePackageResponse>> Handle(
        GenerateJourneyOfflinePackageQuery request,
        CancellationToken cancellationToken)
    {
        var filter = (request.Filter ?? new OfflineInfoFilter()).Resolve();
        if (filter.IsFailure)
            return Result.Failure<OfflinePackageResponse>(filter.Error);

        var journey = await _journeyRepository.GetByIdAsync(request.JourneyId, cancellationToken);
        if (journey is null)
        {
            return Result.Failure<OfflinePackageResponse>(Error.NotFound(
                "Journey.NotFound",
                $"Journey '{request.JourneyId}' was not found."));
        }

        var auth = await _authorizer.AuthorizeAsync(journey, allowPublicRead: true, cancellationToken);
        if (auth.IsFailure)
        {
            return Result.Failure<OfflinePackageResponse>(auth.Error);
        }

        var itinerary = journey.Days
            .OrderBy(day => day.DayNumber)
            .Select(day => new OfflineItineraryDayPlan(
                day.DayNumber,
                day.Date,
                day.Items
                    .OrderBy(item => item.SortOrder)
                    .Select(item => new OfflineItineraryItemPlan(
                        item.DestinationId, item.StartTime, item.EndTime, item.Transport.ToString()))
                    .ToList()))
            .ToList();

        var destinationIds = itinerary
            .SelectMany(day => day.Items)
            .Select(item => item.DestinationId)
            .Distinct()
            .ToList();

        if (destinationIds.Count == 0)
            return Result.Failure<OfflinePackageResponse>(OfflineErrors.EmptyJourney);

        return await _content.BuildPackageAsync(
            destinationIds, request.Languages, filter.Value, journey.Id, itinerary, cancellationToken);
    }
}
