using MediatR;
using Voyara.Application.CostEstimation.Services;
using Voyara.Application.Currency;
using Voyara.Application.DTOs;
using Voyara.Application.Planning.Services;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.CostEstimation.Queries.EstimateTransportationCost;

/// <summary>
/// Handles transportation cost estimation for a journey.
/// </summary>
public sealed class EstimateTransportationCostQueryHandler
    : IRequestHandler<EstimateTransportationCostQuery, Result<CategoryCostEstimateResponse>>
{
    private readonly IJourneyRepository _journeyRepository;
    private readonly ITransportationCostEstimator _transportationCostEstimator;
    private readonly IJourneyAccessAuthorizer _authorizer;

    /// <summary>
    /// Initializes a new instance of <see cref="EstimateTransportationCostQueryHandler"/>.
    /// </summary>
    public EstimateTransportationCostQueryHandler(
        IJourneyRepository journeyRepository,
        ITransportationCostEstimator transportationCostEstimator,
        IJourneyAccessAuthorizer authorizer)
    {
        _journeyRepository = journeyRepository;
        _transportationCostEstimator = transportationCostEstimator;
        _authorizer = authorizer;
    }

    /// <inheritdoc />
    public async Task<Result<CategoryCostEstimateResponse>> Handle(
        EstimateTransportationCostQuery request,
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
        var estimate = await _transportationCostEstimator.EstimateAsync(journey, currency, cancellationToken);

        return estimate;
    }
}
