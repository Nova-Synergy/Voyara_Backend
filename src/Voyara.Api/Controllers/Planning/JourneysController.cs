using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Contracts.Offline;
using Voyara.Api.Contracts.Planning;
using Voyara.Api.Localization;
using Voyara.Application.DTOs;
using Voyara.Application.CostEstimation.Commands.GenerateCostEstimate;
using Voyara.Application.CostEstimation.Queries.ConvertCostBreakdown;
using Voyara.Application.CostEstimation.Queries.EstimateAccommodationCost;
using Voyara.Application.CostEstimation.Queries.EstimateActivitiesCost;
using Voyara.Application.CostEstimation.Queries.EstimateTransportationCost;
using Voyara.Application.CostEstimation.Queries.GetJourneyCostBreakdown;
using Voyara.Application.OfflineInformation.Queries.GenerateJourneyOfflinePackage;
using Voyara.Application.Planning.Commands.AddJourneyItem;
using Voyara.Application.Planning.Commands.CustomizeJourney;
using Voyara.Application.Planning.Commands.GenerateJourney;
using Voyara.Application.Planning.Commands.MoveJourneyItem;
using Voyara.Application.Planning.Commands.RemoveJourneyItem;
using Voyara.Application.Planning.Commands.UpdateJourney;
using Voyara.Application.Planning.Queries.GetJourneyById;
using Voyara.Application.Planning.Queries.ValidateJourney;

namespace Voyara.Api.Controllers.Planning;

/// <summary>
/// Journey itinerary management endpoints.
/// </summary>
[Authorize]
[Route("api/v1/[controller]")]
public sealed class JourneysController : BaseApiController
{
    /// <summary>
    /// Gets a journey itinerary by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the journey.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(JourneyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetJourneyByIdQuery(id), cancellationToken));

    /// <summary>
    /// Validates business invariants, daily capacity, and scheduling feasibility for a journey.
    /// </summary>
    /// <param name="id">The unique identifier of the journey to validate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}/validate")]
    [ProducesResponseType(typeof(JourneyValidationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Validate(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ValidateJourneyQuery(id), cancellationToken));

    /// <summary>
    /// Generates a new AI-synthesized journey itinerary from travel requirements.
    /// </summary>
    /// <param name="request">The journey generation parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("generate")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Generate(
        [FromBody] GenerateJourneyRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new GenerateJourneyCommand(
                request.Title,
                request.DurationDays,
                request.Interests ?? Array.Empty<string>(),
                request.TravelStyle ?? "Balanced",
                request.TransportPreference ?? "Walking",
                request.Country,
                request.BudgetAmount,
                request.BudgetCurrency),
            cancellationToken));

    /// <summary>
    /// Moves an itinerary stop item to another day or sequence order within the journey.
    /// </summary>
    /// <param name="id">The unique identifier of the journey.</param>
    /// <param name="itemId">The unique identifier of the item to move.</param>
    /// <param name="request">Target day number and order.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPut("{id:guid}/items/{itemId:guid}/move")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> MoveItem(
        Guid id,
        Guid itemId,
        [FromBody] MoveJourneyItemRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new MoveJourneyItemCommand(id, itemId, request.TargetDayNumber, request.NewOrder),
            cancellationToken));

    /// <summary>
    /// Adds a destination stop to an itinerary day in the journey.
    /// </summary>
    /// <param name="id">The unique identifier of the journey.</param>
    /// <param name="request">Stop details (destination, day number, time window, transport).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:guid}/items")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AddItem(
        Guid id,
        [FromBody] AddJourneyItemRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new AddJourneyItemCommand(
                id,
                request.DayNumber,
                request.DestinationId,
                request.CityId,
                request.StartTime,
                request.EndTime,
                request.Transport),
            cancellationToken));

    /// <summary>
    /// Removes a destination stop from the journey itinerary.
    /// </summary>
    /// <param name="id">The unique identifier of the journey.</param>
    /// <param name="itemId">The unique identifier of the stop to remove.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpDelete("{id:guid}/items/{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RemoveItem(
        Guid id,
        Guid itemId,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new RemoveJourneyItemCommand(id, itemId), cancellationToken));

    /// <summary>
    /// Updates journey title or status.
    /// </summary>
    /// <param name="id">The unique identifier of the journey.</param>
    /// <param name="request">Update parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateJourneyRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new UpdateJourneyCommand(id, request.Title, request.Status), cancellationToken));

    /// <summary>
    /// Customizes an existing journey using natural language instructions.
    /// </summary>
    /// <param name="id">The unique identifier of the journey.</param>
    /// <param name="request">Customization instruction.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:guid}/customize")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Customize(
        Guid id,
        [FromBody] CustomizeJourneyRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new CustomizeJourneyCommand(id, request.Instruction), cancellationToken));

    /// <summary>
    /// Calculates transportation cost estimates for a journey itinerary.
    /// </summary>
    /// <param name="id">The unique identifier of the journey.</param>
    /// <param name="currency">Optional currency code (defaults to USD).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}/cost/transportation")]
    [ProducesResponseType(typeof(CategoryCostEstimateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EstimateTransportationCost(
        Guid id,
        [FromQuery] string? currency,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new EstimateTransportationCostQuery(id, currency), cancellationToken));

    /// <summary>
    /// Calculates accommodation cost estimates for a journey itinerary.
    /// </summary>
    /// <param name="id">The unique identifier of the journey.</param>
    /// <param name="currency">Optional currency code (defaults to USD).</param>
    /// <param name="tier">Optional lodging tier (e.g. Budget, Standard, Luxury).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}/cost/accommodation")]
    [ProducesResponseType(typeof(CategoryCostEstimateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EstimateAccommodationCost(
        Guid id,
        [FromQuery] string? currency,
        [FromQuery] string? tier,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new EstimateAccommodationCostQuery(id, currency, tier), cancellationToken));

    /// <summary>
    /// Calculates activities and tickets cost estimates for a journey itinerary.
    /// </summary>
    /// <param name="id">The unique identifier of the journey.</param>
    /// <param name="currency">Optional currency code (defaults to USD).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}/cost/activities")]
    [ProducesResponseType(typeof(CategoryCostEstimateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EstimateActivitiesCost(
        Guid id,
        [FromQuery] string? currency,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new EstimateActivitiesCostQuery(id, currency), cancellationToken));

    /// <summary>
    /// Generates and records an itemized cost estimate snapshot for a journey itinerary.
    /// </summary>
    /// <param name="id">The unique identifier of the journey.</param>
    /// <param name="request">Optional estimation preferences (currency and lodging tier).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpPost("{id:guid}/cost-estimate")]
    [ProducesResponseType(typeof(CostEstimateResultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GenerateCostEstimate(
        Guid id,
        [FromBody] GenerateCostEstimateRequest? request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new GenerateCostEstimateCommand(id, request?.Currency, request?.LodgingTier),
            cancellationToken));

    /// <summary>
    /// Retrieves the comprehensive cost breakdown and itemized estimates for a journey.
    /// </summary>
    /// <param name="id">The unique identifier of the journey.</param>
    /// <param name="currency">Optional target currency code; a stored estimate keeps its currency when omitted.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}/cost-breakdown")]
    [ProducesResponseType(typeof(JourneyCostBreakdownResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetCostBreakdown(
        Guid id,
        [FromQuery] string? currency,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetJourneyCostBreakdownQuery(id, currency), cancellationToken));

    /// <summary>
    /// Converts a journey's cost breakdown to a requested target currency using current exchange rates.
    /// </summary>
    /// <param name="id">The unique identifier of the journey.</param>
    /// <param name="targetCurrency">The ISO currency code to convert into (e.g. EUR, GBP).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}/cost-breakdown/convert")]
    [ProducesResponseType(typeof(ConvertedCostBreakdownResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConvertCostBreakdown(
        Guid id,
        [FromQuery] string targetCurrency,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ConvertCostBreakdownQuery(id, targetCurrency), cancellationToken));

    /// <summary>
    /// Generates an offline travel package for the destinations of a journey, including its itinerary.
    /// </summary>
    /// <param name="id">The unique identifier of the journey.</param>
    /// <param name="filter">What to keep; also carries the preferred language.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet("{id:guid}/offline-package")]
    [ProducesResponseType(typeof(OfflinePackageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetOfflinePackage(
        Guid id,
        [FromQuery] OfflineFilterRequest filter,
        CancellationToken cancellationToken)
    {
        Response.Headers.Append("Vary", "Accept-Language");

        var query = new GenerateJourneyOfflinePackageQuery(
            id, Request.GetPreferredLanguages(filter.Lang), filter.ToFilter());
        return HandleResult(await Sender.Send(query, cancellationToken));
    }
}
