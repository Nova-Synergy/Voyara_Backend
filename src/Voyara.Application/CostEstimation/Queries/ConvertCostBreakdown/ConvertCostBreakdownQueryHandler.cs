using System.Globalization;
using MediatR;
using Voyara.Application.CostEstimation.Services;
using Voyara.Application.Currency;
using Voyara.Application.Currency.Services;
using Voyara.Application.DTOs;
using Voyara.Application.Planning.Services;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.CostEstimation.Queries.ConvertCostBreakdown;

/// <summary>
/// Handles converting a journey's cost breakdown to a requested target currency using foreign exchange rates.
/// </summary>
public sealed class ConvertCostBreakdownQueryHandler
    : IRequestHandler<ConvertCostBreakdownQuery, Result<ConvertedCostBreakdownResponse>>
{
    private const string DisclaimerFormat =
        "Converted using indicative exchange rate 1 {0} = {1:0.######} {2}. Provider tariffs and conversion fees may apply.";

    private readonly IJourneyRepository _journeyRepository;
    private readonly ITransportationCostEstimator _transportationEstimator;
    private readonly IAccommodationCostEstimator _accommodationEstimator;
    private readonly IActivitiesCostEstimator _activitiesEstimator;
    private readonly ICurrencyConverter _currencyConverter;
    private readonly IJourneyAccessAuthorizer _authorizer;

    /// <summary>
    /// Initializes a new instance of <see cref="ConvertCostBreakdownQueryHandler"/>.
    /// </summary>
    public ConvertCostBreakdownQueryHandler(
        IJourneyRepository journeyRepository,
        ITransportationCostEstimator transportationEstimator,
        IAccommodationCostEstimator accommodationEstimator,
        IActivitiesCostEstimator activitiesEstimator,
        ICurrencyConverter currencyConverter,
        IJourneyAccessAuthorizer authorizer)
    {
        _journeyRepository = journeyRepository;
        _transportationEstimator = transportationEstimator;
        _accommodationEstimator = accommodationEstimator;
        _activitiesEstimator = activitiesEstimator;
        _currencyConverter = currencyConverter;
        _authorizer = authorizer;
    }

    /// <inheritdoc />
    public async Task<Result<ConvertedCostBreakdownResponse>> Handle(
        ConvertCostBreakdownQuery request,
        CancellationToken cancellationToken)
    {
        var journey = await _journeyRepository.GetByIdAsync(request.JourneyId, cancellationToken);
        if (journey is null)
        {
            return Result.Failure<ConvertedCostBreakdownResponse>(Error.NotFound(
                "Journey.NotFound",
                $"Journey '{request.JourneyId}' was not found."));
        }

        var auth = await _authorizer.AuthorizeAsync(journey, allowPublicRead: true, cancellationToken);
        if (auth.IsFailure)
        {
            return Result.Failure<ConvertedCostBreakdownResponse>(auth.Error);
        }

        if (string.IsNullOrWhiteSpace(request.TargetCurrency))
        {
            return Result.Failure<ConvertedCostBreakdownResponse>(Error.Validation(
                "Currency.Required",
                "Target currency is required."));
        }

        var targetCurrency = request.TargetCurrency.Trim().ToUpperInvariant();

        // 1. Determine base lines and categories from latest snapshot or dynamic estimation
        var latestSnapshot = journey.CostSnapshots.OrderByDescending(s => s.CalculatedAt).FirstOrDefault();

        string baseCurrency;
        Guid? estimateId = null;
        List<CostLineResponse> baseLines;
        List<CategoryCostEstimateResponse> baseCategories;
        decimal baseMin;
        decimal baseMax;

        if (latestSnapshot is not null)
        {
            estimateId = latestSnapshot.Id;
            baseCurrency = latestSnapshot.TotalCost.Currency;
            baseMin = latestSnapshot.EstimatedRange?.Minimum.Amount ?? (latestSnapshot.TotalCost.Amount * 0.85m);
            baseMax = latestSnapshot.EstimatedRange?.Maximum.Amount ?? (latestSnapshot.TotalCost.Amount * 1.25m);

            baseLines = latestSnapshot.Lines
                .Select(l => new CostLineResponse(l.Description, l.Amount.Amount, l.Amount.Currency, l.Category.ToString()))
                .ToList();

            baseCategories = latestSnapshot.Lines
                .GroupBy(l => l.Category)
                .Select(g => new CategoryCostEstimateResponse(
                    g.Key.ToString(),
                    g.Sum(l => l.Amount.Amount),
                    g.Sum(l => l.Amount.Amount) * 0.85m,
                    g.Sum(l => l.Amount.Amount) * 1.25m,
                    baseCurrency,
                    g.Select(l => new CostLineResponse(l.Description, l.Amount.Amount, l.Amount.Currency, l.Category.ToString())).ToList()))
                .ToList();
        }
        else
        {
            baseCurrency = CurrencyCodes.Default;
            var tResult = await _transportationEstimator.CalculateDomainLinesAsync(journey, baseCurrency, cancellationToken);
            if (tResult.IsFailure)
                return Result.Failure<ConvertedCostBreakdownResponse>(tResult.Error);

            var (tLines, tRange) = tResult.Value;

            var aResult = await _accommodationEstimator.CalculateDomainLinesAsync(journey, baseCurrency, tier: "Standard", cancellationToken);
            if (aResult.IsFailure)
                return Result.Failure<ConvertedCostBreakdownResponse>(aResult.Error);

            var (aLines, aRange) = aResult.Value;

            var actResult = await _activitiesEstimator.CalculateDomainLinesAsync(journey, baseCurrency, cancellationToken);
            if (actResult.IsFailure)
                return Result.Failure<ConvertedCostBreakdownResponse>(actResult.Error);

            var (actLines, actRange) = actResult.Value;

            baseCategories = new List<CategoryCostEstimateResponse>
            {
                new(
                    CostCategory.Transportation.ToString(),
                    tLines.Sum(l => l.Amount.Amount),
                    tRange.Minimum.Amount,
                    tRange.Maximum.Amount,
                    baseCurrency,
                    tLines.Select(l => new CostLineResponse(l.Description, l.Amount.Amount, l.Amount.Currency, l.Category.ToString())).ToList()),

                new(
                    CostCategory.Accommodation.ToString(),
                    aLines.Sum(l => l.Amount.Amount),
                    aRange.Minimum.Amount,
                    aRange.Maximum.Amount,
                    baseCurrency,
                    aLines.Select(l => new CostLineResponse(l.Description, l.Amount.Amount, l.Amount.Currency, l.Category.ToString())).ToList()),

                new(
                    CostCategory.Activities.ToString(),
                    actLines.Sum(l => l.Amount.Amount),
                    actRange.Minimum.Amount,
                    actRange.Maximum.Amount,
                    baseCurrency,
                    actLines.Select(l => new CostLineResponse(l.Description, l.Amount.Amount, l.Amount.Currency, l.Category.ToString())).ToList())
            };

            baseLines = tLines.Concat(aLines).Concat(actLines)
                .Select(l => new CostLineResponse(l.Description, l.Amount.Amount, l.Amount.Currency, l.Category.ToString()))
                .ToList();

            baseMin = tRange.Minimum.Amount + aRange.Minimum.Amount + actRange.Minimum.Amount;
            baseMax = tRange.Maximum.Amount + aRange.Maximum.Amount + actRange.Maximum.Amount;
        }

        // 2. Fetch the exchange rate
        var quoteResult = await _currencyConverter.GetQuoteAsync(baseCurrency, targetCurrency, cancellationToken);
        if (quoteResult.IsFailure)
        {
            return Result.Failure<ConvertedCostBreakdownResponse>(quoteResult.Error);
        }

        var quote = quoteResult.Value;
        var rate = quote.Rate;

        // 3. Convert all figures
        var convertedLines = quote.Convert(baseLines);
        var convertedCategories = quote.Convert(baseCategories);
        var convertedTotal = convertedLines.Sum(l => l.Amount);
        var convertedMin = quote.Convert(baseMin);
        var convertedMax = quote.Convert(baseMax);

        var disclaimer = string.Format(
            CultureInfo.InvariantCulture, DisclaimerFormat, baseCurrency, rate, targetCurrency);

        if (quote.IsStale)
        {
            disclaimer += " The rate may be out of date because the rate service is unavailable.";
        }

        return new ConvertedCostBreakdownResponse(
            journey.Id,
            estimateId,
            baseCurrency,
            targetCurrency,
            rate,
            convertedTotal,
            convertedMin,
            convertedMax,
            convertedCategories,
            convertedLines,
            disclaimer);
    }
}
