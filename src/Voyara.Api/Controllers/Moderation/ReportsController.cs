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
    /// <returns><c>201 Created</c> with the new report's identifier.</returns>
    [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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
