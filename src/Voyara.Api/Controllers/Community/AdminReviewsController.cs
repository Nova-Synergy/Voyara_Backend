using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.Community;
using Voyara.Application.Community.Commands.ApproveReview;
using Voyara.Application.Community.Commands.RejectReview;
using Voyara.Application.Community.Queries.GetAdminReviews;
using Voyara.Application.Community.Queries.GetAdminReviewCounts;
using Voyara.Domain.Enums;

namespace Voyara.Api.Controllers.Community;

/// <summary>Administrator endpoints for moderating community reviews.</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/reviews")]
public sealed class AdminReviewsController : BaseApiController
{
    /// <summary>Lists reviews for administrator moderation.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.DTOs.AdminReviewResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] ReviewStatus? status,
        [FromQuery] string? search,
        [FromQuery(Name = "rating")] int? minimumRating,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(new GetAdminReviewsQuery(status, search, minimumRating, page, pageSize), cancellationToken));

    /// <summary>Returns moderation counts grouped by review status.</summary>
    [HttpGet("counts")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.ReviewCountsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Counts(CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetAdminReviewCountsQuery(), cancellationToken));

    /// <summary>Approves a pending or reported review.</summary>
/// <remarks>HTTP POST /api/v1/admin/reviews/{id:guid}/approve. Requires authentication and administrator authorization.</remarks>
/// <param name="id">Identifier of the approve addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the new resource identifier.</response>/// <response code="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Approve(
        Guid id,
        CancellationToken cancellationToken)
        => HandleResult(
            await Sender.Send(
                new ApproveReviewCommand(id),
                cancellationToken));

    /// <summary>Rejects a pending or reported review with a reason.</summary>
/// <remarks>HTTP POST /api/v1/admin/reviews/{id:guid}/reject. Requires authentication and administrator authorization.</remarks>
/// <param name="id">Identifier of the reject addressed by this operation.</param>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
///     /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns><returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the new resource identifier.</response><response code="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Reject(
        Guid id,
        [FromBody] RejectReviewRequest request,
        CancellationToken cancellationToken)
        => HandleResult(
            await Sender.Send(
                new RejectReviewCommand(id, request.Reason),
                cancellationToken));
}
