using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.Moderation;
using Voyara.Application.Moderation.Commands.DismissReport;
using Voyara.Application.Moderation.Commands.RecordReportOutcome;
using Voyara.Application.Moderation.Commands.ResolveReport;
using Voyara.Application.Moderation.Commands.StartReportInvestigation;
using Voyara.Application.Moderation.Queries.GetReportAuditTrail;
using Voyara.Application.Moderation.Queries.GetReportById;
using Voyara.Application.Moderation.Queries.GetReports;
using Voyara.Domain.Enums;

namespace Voyara.Api.Controllers.Moderation;

/// <summary>
/// Admin moderation queue (F29-02 to F29-06). A report moves
/// <c>Reported → Investigation → ActionTaken → Resolved</c>, or <c>Investigation → Resolved</c> when dismissed.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/reports")]
public sealed class AdminReportsController : BaseApiController
{
    /// <summary>Lists reports with optional filters and paging; newest first unless <c>oldestFirst</c> is set.</summary>
/// <remarks>HTTP GET /api/v1/admin/reports. Requires authentication and administrator authorization.</remarks>
/// <param name="status">Optional status value used to filter or select the requested data.</param>
/// <param name="targetType">Optional target type value used to filter or select the requested data.</param>
/// <param name="targetId">Identifier of the target associated with this operation.</param>
/// <param name="reporterId">Identifier of the reporter associated with this operation.</param>
/// <param name="reason">Explanation supplied for the requested rejection or moderation action.</param>
/// <param name="actionTaken">Optional action taken value used to filter or select the requested data.</param>
/// <param name="resolvedBy">Optional resolved by value used to filter or select the requested data.</param>
/// <param name="createdFrom">Optional created from value used to filter or select the requested data.</param>
/// <param name="createdTo">Optional created to value used to filter or select the requested data.</param>
/// <param name="oldestFirst">Optional oldest first value used to filter or select the requested data.</param>
/// <param name="page">One-based page number to return.</param>
/// <param name="pageSize">Maximum number of items to include in a page.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with a collection of report records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of report records.</response>/// <response code="200">The request succeeded and returned the paged result&lt;report response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.Moderation.DTOs.ReportResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> List(
        [FromQuery] ReportStatus? status,
        [FromQuery] ReportTargetType? targetType,
        [FromQuery] Guid? targetId,
        [FromQuery] Guid? reporterId,
        [FromQuery] string? reason,
        [FromQuery] ModerationAction? actionTaken,
        [FromQuery] Guid? resolvedBy,
        [FromQuery] DateTimeOffset? createdFrom,
        [FromQuery] DateTimeOffset? createdTo,
        [FromQuery] bool oldestFirst = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetReportsQuery(
                status, targetType, targetId, reporterId, reason, actionTaken, resolvedBy,
                createdFrom, createdTo, oldestFirst, page, pageSize),
            cancellationToken));

    /// <summary>Gets one report, including the moderation actions available on it right now.</summary>
/// <remarks>HTTP GET /api/v1/admin/reports/{id:guid}. Requires authentication and administrator authorization.</remarks>
/// <param name="id">Identifier of the report addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
///     /// <returns>The operation returns <c>200 OK</c> with the report representation on success.</returns><returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the report representation.</response><response code="200">The request succeeded and returned the report data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(global::Voyara.Application.Moderation.DTOs.ReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetReportByIdQuery(id), cancellationToken));

    /// <summary>Gets the history of a report in chronological order: who did what and when.</summary>
/// <remarks>HTTP GET /api/v1/admin/reports/{id:guid}/audit. Requires authentication and administrator authorization.</remarks>
/// <param name="id">Identifier of the audit addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with a collection of audit log records on success.</returns>urns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned a collection of audit log records.</response>ponse code="200">The request succeeded and returned the i read only list&lt;audit log response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:guid}/audit")]
    [ProducesResponseType(typeof(IReadOnlyList<global::Voyara.Application.Moderation.DTOs.AuditLogResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAuditTrail(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetReportAuditTrailQuery(id), cancellationToken));

    /// <summary>Starts investigating a report (<c>Reported → Investigation</c>).</summary>
/// <remarks>HTTP POST /api/v1/admin/reports/{id:guid}/investigate. Requires authentication and administrator authorization.</remarks>
/// <param name="id">Identifier of the investigate addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <respons    /// <response code="200">The request succeeded and returned the new resource identifier.</response>e code="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("{id:guid}/investigate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> StartInvestigation(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new StartReportInvestigationCommand(id), cancellationToken));

    /// <summary>
    /// Takes a moderation action on the reported item and moves the report to <c>ActionTaken</c>.
    /// Only allowed while the report is under investigation.
    /// </summary>
/// <remarks>HTTP POST /api/v1/admin/reports/{id:guid}/resolve. Requires authentication and administrator authorization.</remarks>
/// <param name="id">Identifier of the resolve addressed by this operation.</param>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns>The    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns> response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response co    /// <response code="200">The request succeeded and returned the new resource identifier.</response>de="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("{id:guid}/resolve")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Resolve(
        Guid id,
        [FromBody] ResolveReportRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ResolveReportCommand(id, request.Action), cancellationToken));

    /// <summary>Records the outcome of an action and closes the report (<c>ActionTaken → Resolved</c>).</summary>
/// <remarks>HTTP POST /api/v1/admin/reports/{id:guid}/outcome. Requires authentication and administrator authorization.</remarks>
/// <param name="id">Identifier of the outcome addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns>The res    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>ponse is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="    /// <response code="200">The request succeeded and returned the new resource identifier.</response>200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("{id:guid}/outcome")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RecordOutcome(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new RecordReportOutcomeCommand(id), cancellationToken));

    /// <summary>Dismisses a report that is under investigation without any action (<c>Investigation → Resolved</c>).</summary>
/// <remarks>HTTP POST /api/v1/admin/reports/{id:guid}/dismiss. Requires authentication and administrator authorization.</remarks>
/// <param name="id">Identifier of the dismis addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns>The respons    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>e is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200"    /// <response code="200">The request succeeded and returned the new resource identifier.</response>>The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("{id:guid}/dismiss")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Dismiss(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new DismissReportCommand(id), cancellationToken));
}
