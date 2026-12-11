using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.Community;
using Voyara.Application.Community.Commands.CreateReview;
using Voyara.Application.Community.Commands.DeleteReview;
using Voyara.Application.Community.Commands.UpdateReview;

namespace Voyara.Api.Controllers.Community;

/// <summary>
/// Endpoints for managing reviews submitted by the current tourist.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.TouristOnly)]
[Route("api/v1/reviews")]
public sealed class ReviewsController : BaseApiController
{
    /// <summary>
    /// Creates a review for a destination.
    /// </summary>
    /// <param name="request">The request payload containing the destination ID, rating, review text, and visit date.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The operation returns <c>201 Created</c> with the new resource identifier on success.</returns>    /// <returns>
    /// A <see cref="StatusCodes.Status201Created"/> response containing the created review identifier on success;
    /// otherwise, a mapped error response.
    /// </returns>
/// <remarks>HTTP POST /api/v1/reviews. Requires authentication and tourist authorization.</remarks>
    /// <response code="201">The resource was created and the new resource identifier is returned.</response>/// <response code="201">The resource was created and its identifier is returned.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        [FromBody] CreateReviewRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new CreateReviewCommand(
                request.DestinationId,
                request.Rating,
                request.Text,
                request.VisitDate),
            cancellationToken);

        return result.IsSuccess
            ? StatusCode(
                StatusCodes.Status201Created,
                new { id = result.Value })
            : HandleResult(result);
    }

    /// <summary>
    /// Updates a review owned by the current tourist.
    /// </summary>
    /// <param name="id">The unique identifier of the review to update.</param>
    /// <param name="request">The request payload containing the updated rating, review text, and visit date.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>/// <returns>The response is <c>201 Created</c> and contains the created resource or its identifier on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <remarks>HTTP PUT /api/v1/reviews/{id:guid}. Requires authentication and tourist authorization.</remarks>
///     /// <response code="200">The request succeeded and returned the new resource identifier.</response><response code="200">The request succeeded and returned the data data.</response>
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
        [FromBody] UpdateReviewRequest request,
        CancellationToken cancellationToken)
        => HandleResult(
            await Sender.Send(
                new UpdateReviewCommand(
                    id,
                    request.Rating,
                    request.Text,
                    request.VisitDate),
                cancellationToken));

    /// <summary>
    /// Deletes a review owned by the current tourist.
    /// </summary>
    /// <param name="id">The unique identifier of the review to delete.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    ///     /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns><returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <remarks>HTTP DELETE /api/v1/reviews/{id:guid}. Requires authentication and tourist authorization.</remarks>
/// <res    /// <response code="200">The request succeeded and returned the new resource identifier.</response>ponse code="200">The request succeeded and returned the data data.</response>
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
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
        => HandleResult(
            await Sender.Send(
                new DeleteReviewCommand(id),
                cancellationToken));
}