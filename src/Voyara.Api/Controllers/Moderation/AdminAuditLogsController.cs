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
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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
