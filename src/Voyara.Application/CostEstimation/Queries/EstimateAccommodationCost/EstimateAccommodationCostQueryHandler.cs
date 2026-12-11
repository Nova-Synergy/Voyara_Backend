using MediatR;
using Voyara.Application.CostEstimation.Services;
using Voyara.Application.Currency;
using Voyara.Application.DTOs;
using Voyara.Application.Planning.Services;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.CostEstimation.Queries.EstimateAccommodationCost;

/// <summary>
/// Handles accommodation cost estimation for a journey.
/// </summary>
public sealed class EstimateAccommodationCostQueryHandler
    : IRequestHandler<EstimateAccommodationCostQuery, Result<CategoryCostEstimateResponse>>
{
    private readonly IJourneyRepository _journeyRepository;
    private readonly IAccommodationCostEstimator _accommodationCostEstimator;
    private readonly IJourneyAccessAuthorizer _authorizer;

    /// <summary>
    /// Initializes a new instance of <see cref="EstimateAccommodationCostQueryHandler"/>.
    /// </summary>
    public EstimateAccommodationCostQueryHandler(
        IJourneyRepository journeyRepository,
        IAccommodationCostEstimator accommodationCostEstimator,
        IJourneyAccessAuthorizer authorizer)
    {
        _journeyRepository = journeyRepository;
        _accommodationCostEstimator = accommodationCostEstimator;
        _authorizer = authorizer;
    }

    /// <inheritdoc />
    public async Task<Result<CategoryCostEstimateResponse>> Handle(
        EstimateAccommodationCostQuery request,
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
        var estimate = await _accommodationCostEstimator.EstimateAsync(
            journey,
            currency,
            request.Tier,
            cancellationToken);

        return estimate;
    }
}
