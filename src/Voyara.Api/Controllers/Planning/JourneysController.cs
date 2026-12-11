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
/// <remarks>HTTP GET /api/v1/Journeys/{id:guid}. Requires authentication.</remarks>
    /// <returns>The operation returns <c>200 OK</c> with the journey representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the journey representation.</response>/// <response code="200">The request succeeded and returned the journey data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.JourneyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetJourneyByIdQuery(id), cancellationToken));

    /// <summary>
    /// Validates business invariants, daily capacity, and scheduling feasibility for a journey.
    /// </summary>
    /// <param name="id">The unique identifier of the journey to validate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP GET /api/v1/Journeys/{id:guid}/validate. Requires authentication.</remarks>
///     /// <returns>The operation returns <c>200 OK</c> with the journey validation representation on success.</returns><returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the journey validation representation.</response><response code="200">The request succeeded and returned the journey validation data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:guid}/validate")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.JourneyValidationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Validate(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ValidateJourneyQuery(id), cancellationToken));

    /// <summary>
    /// Generates a new AI-synthesized journey itinerary from travel requirements.
    /// </summary>
    /// <param name="request">The journey generation parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP POST /api/v1/Journeys/generate. Requires authentication.</remarks>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with the resource identifier on success.</returns>urns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned the resource identifier.</response>ponse code="200">The request succeeded and returned the guid data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("generate")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP PUT /api/v1/Journeys/{id:guid}/items/{itemId:guid}/move. Requires authentication.</remarks>
/// <returns    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <respons    /// <response code="200">The request succeeded and returned the new resource identifier.</response>e code="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPut("{id:guid}/items/{itemId:guid}/move")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP POST /api/v1/Journeys/{id:guid}/items. Requires authentication.</remarks>
/// <returns>The    /// <returns>The operation returns <c>200 OK</c> with the resource identifier on success.</returns> response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response co    /// <response code="200">The request succeeded and returned the resource identifier.</response>de="200">The request succeeded and returned the guid data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("{id:guid}/items")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP DELETE /api/v1/Journeys/{id:guid}/items/{itemId:guid}. Requires authentication.</remarks>
/// <returns>The res    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>ponse is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="    /// <response code="200">The request succeeded and returned the new resource identifier.</response>200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpDelete("{id:guid}/items/{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP PUT /api/v1/Journeys/{id:guid}. Requires authentication.</remarks>
/// <returns>The respons    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>e is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200"    /// <response code="200">The request succeeded and returned the new resource identifier.</response>>The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP POST /api/v1/Journeys/{id:guid}/customize. Requires authentication.</remarks>
/// <returns>The response is    /// <returns>The operation returns <c>200 OK</c> with the requested text value on success.</returns> <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200">The    /// <response code="200">The request succeeded and returned the requested text value.</response> request succeeded and returned the string data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("{id:guid}/customize")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP GET /api/v1/Journeys/{id:guid}/cost/transportation. Requires authentication.</remarks>
/// <returns>The response is <c>    /// <returns>The operation returns <c>200 OK</c> with the category cost estimate representation on success.</returns>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200">The req    /// <response code="200">The request succeeded and returned the category cost estimate representation.</response>uest succeeded and returned the category cost estimate data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:guid}/cost/transportation")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.CategoryCostEstimateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP GET /api/v1/Journeys/{id:guid}/cost/accommodation. Requires authentication.</remarks>
/// <returns>The response is <c>200     /// <returns>The operation returns <c>200 OK</c> with the category cost estimate representation on success.</returns>OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200">The request    /// <response code="200">The request succeeded and returned the category cost estimate representation.</response> succeeded and returned the category cost estimate data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:guid}/cost/accommodation")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.CategoryCostEstimateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP GET /api/v1/Journeys/{id:guid}/cost/activities. Requires authentication.</remarks>
/// <returns>The response is <c>200 OK</    /// <returns>The operation returns <c>200 OK</c> with the category cost estimate representation on success.</returns>c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200">The request suc    /// <response code="200">The request succeeded and returned the category cost estimate representation.</response>ceeded and returned the category cost estimate data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:guid}/cost/activities")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.CategoryCostEstimateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP POST /api/v1/Journeys/{id:guid}/cost-estimate. Requires authentication.</remarks>
/// <returns>The response is <c>200 OK</c> a    /// <returns>The operation returns <c>200 OK</c> with the cost estimate result representation on success.</returns>nd contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200">The request succeed    /// <response code="200">The request succeeded and returned the cost estimate result representation.</response>ed and returned the cost estimate result data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("{id:guid}/cost-estimate")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.CostEstimateResultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP GET /api/v1/Journeys/{id:guid}/cost-breakdown. Requires authentication.</remarks>
/// <returns>The response is <c>200 OK</c> and c    /// <returns>The operation returns <c>200 OK</c> with the journey cost breakdown representation on success.</returns>ontains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200">The request succeeded a    /// <response code="200">The request succeeded and returned the journey cost breakdown representation.</response>nd returned the journey cost breakdown data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:guid}/cost-breakdown")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.JourneyCostBreakdownResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP GET /api/v1/Journeys/{id:guid}/cost-breakdown/convert. Requires authentication.</remarks>
/// <returns>The response is <c>200 OK</c> and conta    /// <returns>The operation returns <c>200 OK</c> with the converted cost breakdown representation on success.</returns>ins the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200">The request succeeded and r    /// <response code="200">The request succeeded and returned the converted cost breakdown representation.</response>eturned the converted cost breakdown data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:guid}/cost-breakdown/convert")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.ConvertedCostBreakdownResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP GET /api/v1/Journeys/{id:guid}/offline-package. Requires authentication.</remarks>
/// <returns>The response is <c>200 OK</c> and contains     /// <returns>The operation returns <c>200 OK</c> with the offline package representation on success.</returns>the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200">The request succeeded and retur    /// <response code="200">The request succeeded and returned the offline package representation.</response>ned the offline package data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:guid}/offline-package")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.OfflinePackageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
