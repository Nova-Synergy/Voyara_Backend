using MediatR;
using Voyara.Application.CostEstimation.Services;
using Voyara.Application.Currency;
using Voyara.Application.DTOs;
using Voyara.Application.Planning.Services;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.CostEstimation.Queries.EstimateActivitiesCost;

/// <summary>
/// Handles activities and tickets cost estimation for a journey.
/// </summary>
public sealed class EstimateActivitiesCostQueryHandler
    : IRequestHandler<EstimateActivitiesCostQuery, Result<CategoryCostEstimateResponse>>
{
    private readonly IJourneyRepository _journeyRepository;
    private readonly IActivitiesCostEstimator _activitiesCostEstimator;
    private readonly IJourneyAccessAuthorizer _authorizer;

    /// <summary>
    /// Initializes a new instance of <see cref="EstimateActivitiesCostQueryHandler"/>.
    /// </summary>
    public EstimateActivitiesCostQueryHandler(
        IJourneyRepository journeyRepository,
        IActivitiesCostEstimator activitiesCostEstimator,
        IJourneyAccessAuthorizer authorizer)
    {
        _journeyRepository = journeyRepository;
        _activitiesCostEstimator = activitiesCostEstimator;
        _authorizer = authorizer;
    }

    /// <inheritdoc />
    public async Task<Result<CategoryCostEstimateResponse>> Handle(
        EstimateActivitiesCostQuery request,
        CancellationToken cancellationToken)
    {
        var journey = await _journeyRepository.GetByIdAsync(request.JourneyId, cancellationToken);
        if (journey is null)
        {
            return Result.Failure<CategoryCostEstimateResponse>(Error.NotFound(
                "Journey.NotFound",
                $"Journey '{request.JourneyId}' was not found."));
        }

        var auth = await _authorizer.AuthorizeAsync(journey, allowPublicRead: true, cancellationToken);
        if (auth.IsFailure)
        {
            return Result.Failure<CategoryCostEstimateResponse>(auth.Error);
        }

        var currency = string.IsNullOrWhiteSpace(request.Currency) ? CurrencyCodes.Default : request.Currency;
        var estimate = await _activitiesCostEstimator.EstimateAsync(journey, currency, cancellationToken);

        return estimate;
    }
}
