using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Contracts.Planning;
using Voyara.Application.Trips.Commands.CreateTrip;
using Voyara.Application.Trips.Commands.DeleteTrip;
using Voyara.Application.Trips.Commands.RevokeTripShare;
using Voyara.Application.Trips.Commands.ShareTrip;
using Voyara.Application.Trips.Commands.UpdateTrip;
using Voyara.Application.Trips.Queries.GetMyTrips;
using Voyara.Application.Trips.Queries.GetSharedTripByToken;
using Voyara.Application.Trips.Queries.GetTripById;
using Voyara.Domain.Enums;

namespace Voyara.Api.Controllers.Planning;

/// <summary>
/// Tourist trip management endpoints.
/// </summary>
[Authorize]
[Route("api/v1/[controller]")]
public sealed class TripsController : BaseApiController
{
    /// <summary>
    /// Retrieves a paginated list of trips belonging to the authenticated tourist.
    /// </summary>
    /// <param name="page">1-based page index (defaults to 1).</param>
    /// <param name="pageSize">Number of items per page (defaults to 10).</param>
    /// <param name="status">Optional status filter (e.g. Draft, Upcoming, Ongoing, Completed, Cancelled).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP GET /api/v1/Trips. Requires authentication.</remarks>
    /// <returns>The operation returns <c>200 OK</c> with a collection of trip records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of trip records.</response>/// <response code="200">The request succeeded and returned the paged result&lt;trip response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.DTOs.TripResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMyTrips(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] TripStatus? status = null,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(new GetMyTripsQuery(page, pageSize, status), cancellationToken));

    /// <summary>
    /// Gets a trip by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the trip.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP GET /api/v1/Trips/{id:guid}. No authentication is required.</remarks>
///     /// <returns>The operation returns <c>200 OK</c> with the trip representation on success.</returns><returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the trip representation.</response><response code="200">The request succeeded and returned the trip data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.TripResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetTripByIdQuery(id), cancellationToken));

    /// <summary>
    /// Creates a new tourist trip plan.
    /// </summary>
    /// <param name="request">Trip creation details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP POST /api/v1/Trips. Requires authentication.</remarks>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with the resource identifier on success.</returns>urns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned the resource identifier.</response>ponse code="200">The request succeeded and returned the guid data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateTrip(
        [FromBody] CreateTripRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new CreateTripCommand(
                request.Title,
                request.StartDate,
                request.EndDate,
                request.Visibility,
                request.JourneyId),
            cancellationToken));

    /// <summary>
    /// Updates an existing trip's details, schedule, visibility, or status.
    /// </summary>
    /// <param name="id">The unique identifier of the trip to update.</param>
    /// <param name="request">The updated trip information.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP PUT /api/v1/Trips/{id:guid}. Requires authentication.</remarks>
/// <returns    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <respons    /// <response code="200">The request succeeded and returned the new resource identifier.</response>e code="200">The request succeeded and returned the data data.</response>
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
    public async Task<IActionResult> UpdateTrip(
        Guid id,
        [FromBody] UpdateTripRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new UpdateTripCommand(
                id,
                request.Title,
                request.StartDate,
                request.EndDate,
                request.Visibility,
                request.Status),
            cancellationToken));

    /// <summary>
    /// Generates a secure share link token for a trip.
    /// </summary>
    /// <param name="id">The unique identifier of the trip.</param>
    /// <param name="request">Optional expiration timestamp.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP POST /api/v1/Trips/{id:guid}/share. Requires authentication.</remarks>
/// <returns>The    /// <returns>The operation returns <c>200 OK</c> with the trip share representation on success.</returns> response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response co    /// <response code="200">The request succeeded and returned the trip share representation.</response>de="200">The request succeeded and returned the trip share data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("{id:guid}/share")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.TripShareResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ShareTrip(
        Guid id,
        [FromBody] ShareTripRequest? request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ShareTripCommand(id, request?.ExpiresAt), cancellationToken));

    /// <summary>
    /// Revokes an active share token for a trip, disabling collaborator access.
    /// </summary>
    /// <param name="id">The unique identifier of the trip.</param>
    /// <param name="token">The token string to revoke.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP DELETE /api/v1/Trips/{id:guid}/shares/{token}. Requires authentication.</remarks>
/// <returns>The res    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>ponse is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="    /// <response code="200">The request succeeded and returned the new resource identifier.</response>200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpDelete("{id:guid}/shares/{token}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RevokeShare(
        Guid id,
        string token,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new RevokeTripShareCommand(id, token), cancellationToken));

    /// <summary>
    /// Deletes a trip and revokes associated resources.
    /// </summary>
    /// <param name="id">The unique identifier of the trip to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP DELETE /api/v1/Trips/{id:guid}. Requires authentication.</remarks>
/// <returns>The respons    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>e is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200"    /// <response code="200">The request succeeded and returned the new resource identifier.</response>>The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteTrip(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new DeleteTripCommand(id), cancellationToken));

    /// <summary>
    /// Retrieves a trip plan using an active public/shared link token.
    /// </summary>
    /// <param name="token">The secure random share token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP GET /api/v1/Trips/shared/{token}. No authentication is required.</remarks>
/// <returns>The response is    /// <returns>The operation returns <c>200 OK</c> with the trip representation on success.</returns> <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200">The    /// <response code="200">The request succeeded and returned the trip representation.</response> request succeeded and returned the trip data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [AllowAnonymous]
    [HttpGet("shared/{token}")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.TripResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetSharedTrip(string token, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetSharedTripByTokenQuery(token), cancellationToken));
}
