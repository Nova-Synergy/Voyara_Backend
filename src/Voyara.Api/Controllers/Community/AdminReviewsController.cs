using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.Community;
using Voyara.Application.Community.Commands.ApproveReview;
using Voyara.Application.Community.Commands.RejectReview;

namespace Voyara.Api.Controllers.Community;

/// <summary>Administrator endpoints for moderating community reviews.</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/reviews")]
public sealed class AdminReviewsController : BaseApiController
{
    /// <summary>Approves a pending or reported review.</summary>
    [HttpPost("{id:guid}/approve")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Approve(
        Guid id,
        CancellationToken cancellationToken)
        => HandleResult(
            await Sender.Send(
                new ApproveReviewCommand(id),
                cancellationToken));

    /// <summary>Rejects a pending or reported review with a reason.</summary>
    [HttpPost("{id:guid}/reject")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Reject(
        Guid id,
        [FromBody] RejectReviewRequest request,
        CancellationToken cancellationToken)
        => HandleResult(
            await Sender.Send(
                new RejectReviewCommand(id, request.Reason),
                cancellationToken));
}
