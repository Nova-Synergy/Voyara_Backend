using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Application.Moderation.Queries.GetAuditLogs;

namespace Voyara.Api.Controllers.Moderation;

/// <summary>Moderation audit information: who did what, to what, and when (F29-06).</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/audit-logs")]
public sealed class AdminAuditLogsController : BaseApiController
{
    /// <summary>
    /// Lists audit entries, newest first, with optional filters and paging. For example
    /// <c>?targetType=Review&amp;targetId={id}</c> is the moderation history of one review, and
    /// <c>?action=Moderation.Suspend</c> lists every suspension.
    /// </summary>
/// <remarks>HTTP GET /api/v1/admin/audit-logs. Requires authentication and administrator authorization.</remarks>
/// <param name="actorId">Identifier of the actor associated with this operation.</param>
/// <param name="targetType">Optional target type value used to filter or select the requested data.</param>
/// <param name="targetId">Identifier of the target associated with this operation.</param>
/// <param name="action">Optional action value used to filter or select the requested data.</param>
/// <param name="from">Three-letter ISO 4217 code of the source currency.</param>
/// <param name="to">Three-letter ISO 4217 code of the target currency.</param>
/// <param name="page">One-based page number to return.</param>
/// <param name="pageSize">Maximum number of items to include in a page.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with a collection of audit log records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of audit log records.</response>/// <response code="200">The request succeeded and returned the paged result&lt;audit log response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.Moderation.DTOs.AuditLogResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> List(
        [FromQuery] Guid? actorId,
        [FromQuery] string? targetType,
        [FromQuery] string? targetId,
        [FromQuery] string? action,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetAuditLogsQuery(actorId, targetType, targetId, action, from, to, page, pageSize),
            cancellationToken));
}
