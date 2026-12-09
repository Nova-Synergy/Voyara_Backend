using Voyara.Application.Currency;
using Voyara.Application.Currency.Services;
using Voyara.Application.DTOs;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.TripAndJourney;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.ValueObjects;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.CostEstimation.Services;

/// <summary>
/// Service calculating activities and ticket admission costs for destination stops in a journey.
/// </summary>
public sealed class ActivitiesCostEstimator : IActivitiesCostEstimator
{
    private readonly IDestinationRepository _destinationRepository;
    private readonly ICurrencyConverter _currencyConverter;

    /// <summary>
    /// Initializes a new instance of <see cref="ActivitiesCostEstimator"/>.
    /// </summary>
    /// <param name="destinationRepository">Repository to query destination details and ticket prices.</param>
    /// <param name="currencyConverter">Converts ticket prices and tariffs into the requested currency.</param>
    public ActivitiesCostEstimator(
        IDestinationRepository destinationRepository,
        ICurrencyConverter currencyConverter)
    {
        _destinationRepository = destinationRepository;
        _currencyConverter = currencyConverter;
    }

    /// <inheritdoc />
    public async Task<Result<CategoryCostEstimateResponse>> EstimateAsync(
        Journey journey,
        string currency = "USD",
        CancellationToken cancellationToken = default)
    {
        var calculation = await CalculateDomainLinesAsync(journey, currency, cancellationToken);
        if (calculation.IsFailure)
            return Result.Failure<CategoryCostEstimateResponse>(calculation.Error);

        var (domainLines, range) = calculation.Value;

        var lines = domainLines
            .Select(l => new CostLineResponse(
                l.Description,
                l.Amount.Amount,
                l.Amount.Currency,
                l.Category.ToString()))
            .ToList();

        var total = domainLines.Sum(l => l.Amount.Amount);

        return new CategoryCostEstimateResponse(
            CostCategory.Activities.ToString(),
            total,
            range.Minimum.Amount,
            range.Maximum.Amount,
            range.Minimum.Currency,
            lines);
    }

    /// <inheritdoc />
    public async Task<Result<(IReadOnlyList<CostLine> Lines, CostRange Range)>> CalculateDomainLinesAsync(
        Journey journey,
        string currency = "USD",
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(journey);
        var targetCurrency = string.IsNullOrWhiteSpace(currency) ? CurrencyCodes.Default : CurrencyCodes.Normalize(currency);

        // Nominal fees are in the default currency; ticket prices carry their own currency.
        var tariff = await _currencyConverter.GetQuoteAsync(CurrencyCodes.Default, targetCurrency, cancellationToken);
        if (tariff.IsFailure)
            return Result.Failure<(IReadOnlyList<CostLine>, CostRange)>(tariff.Error);

        var fromTariff = tariff.Value;
        targetCurrency = fromTariff.To;

        var costLines = new List<CostLine>();
        decimal totalMin = 0m;
        decimal totalMax = 0m;

        foreach (var day in journey.Days)
        {
            foreach (var item in day.Items.OrderBy(i => i.SortOrder))
            {
                var destination = await _destinationRepository.GetByIdAsync(item.DestinationId, cancellationToken);

                if (destination is not null)
                {
                    var destName = destination.GetTranslation()?.Name ?? "Destination";

                    // Check for adult ticket or first available ticket price
                    var ticket = destination.TicketPrices.FirstOrDefault(t => t.VisitorType == VisitorType.Adult)
                                 ?? destination.TicketPrices.FirstOrDefault();

                    if (ticket is not null && ticket.Price.Amount > 0)
                    {
                        var ticketQuote = await _currencyConverter.GetQuoteAsync(
                            ticket.Price.Currency, targetCurrency, cancellationToken);
                        if (ticketQuote.IsFailure)
                            return Result.Failure<(IReadOnlyList<CostLine>, CostRange)>(ticketQuote.Error);

                        var ticketAmount = ticketQuote.Value.Convert(ticket.Price.Amount);
                        var money = Money.Create(ticketAmount, targetCurrency);
                        var desc = $"Day {day.DayNumber}: {destName} admission ticket ({ticket.VisitorType})";
                        costLines.Add(new CostLine(CostCategory.Tickets, desc, money));

                        totalMin += ticketAmount * 0.8m; // Discounted/concession rate
                        totalMax += ticketAmount * 1.2m; // Guided / fast-track rate
                    }
                    else
                    {
                        // Nominal sightseeing / activity fee based on duration
                        var nominalFee = destination.EstimatedVisitMinutes > 90 ? 25m : 15m;
                        var money = Money.Create(fromTariff.Convert(nominalFee), targetCurrency);
                        var desc = $"Day {day.DayNumber}: {destName} sightseeing & activity";
                        costLines.Add(new CostLine(CostCategory.Activities, desc, money));

                        totalMin += fromTariff.Convert(nominalFee * 0.7m);
                        totalMax += fromTariff.Convert(nominalFee * 1.4m);
                    }
                }
                else
                {
                    // Fallback nominal activity estimation when destination details are uncatalogued
                    var fallbackFee = 20m;
                    var money = Money.Create(fromTariff.Convert(fallbackFee), targetCurrency);
                    var desc = $"Day {day.DayNumber}: Stop #{item.SortOrder} activity & admission";
                    costLines.Add(new CostLine(CostCategory.Activities, desc, money));

                    totalMin += fromTariff.Convert(10m);
                    totalMax += fromTariff.Convert(35m);
                }
            }
        }

        // If journey has days but no specific items, supply a general activity baseline per day
        if (costLines.Count == 0 && journey.TotalDays > 0)
        {
            var dailyBaseline = 30m;
            for (int dayNum = 1; dayNum <= journey.TotalDays; dayNum++)
            {
                var money = Money.Create(fromTariff.Convert(dailyBaseline), targetCurrency);
                costLines.Add(new CostLine(CostCategory.Activities, $"Day {dayNum}: General city activities & leisure", money));
            }

            totalMin = fromTariff.Convert(dailyBaseline * 0.6m * journey.TotalDays);
            totalMax = fromTariff.Convert(dailyBaseline * 1.5m * journey.TotalDays);
        }

        // The range factors can leave more decimals than the currency has.
        totalMin = Math.Round(totalMin, fromTariff.DecimalPlaces, MidpointRounding.AwayFromZero);
        totalMax = Math.Round(totalMax, fromTariff.DecimalPlaces, MidpointRounding.AwayFromZero);

        var minMoney = Money.Create(Math.Max(0m, totalMin), targetCurrency);
        var maxMoney = Money.Create(Math.Max(totalMin, totalMax), targetCurrency);
        var range = CostRange.Create(minMoney, maxMoney);

        return Result.Success(((IReadOnlyList<CostLine>)costLines.AsReadOnly(), range));
    }
}
