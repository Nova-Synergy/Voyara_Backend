using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Contracts.Moderation;
using Voyara.Application.Moderation.Commands.SubmitReport;

namespace Voyara.Api.Controllers.Moderation;

/// <summary>Lets signed-in users report content or accounts that break the platform rules (F29-01).</summary>
[Authorize]
[Route("api/v1/reports")]
public sealed class ReportsController : BaseApiController
{
    /// <summary>
    /// Files a report against a review, user, guide, destination or content item.
    /// Fails when the item does not exist, belongs to the caller, or was already reported by the caller.
    /// </summary>
    /// <returns>The operation returns <c>201 Created</c> with the new resource identifier on success.</returns>    /// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <remarks>HTTP POST /api/v1/reports. Requires authentication.</remarks>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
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
    public async Task<IActionResult> Submit(
        [FromBody] SubmitReportRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new SubmitReportCommand(request.TargetType, request.TargetId, request.Reason, request.Comment),
            cancellationToken);

        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, new { id = result.Value })
            : HandleResult(result);
    }
}
