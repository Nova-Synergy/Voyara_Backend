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
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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
    [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetReportByIdQuery(id), cancellationToken));

    /// <summary>Gets the history of a report in chronological order: who did what and when.</summary>
    [HttpGet("{id:guid}/audit")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAuditTrail(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetReportAuditTrailQuery(id), cancellationToken));

    /// <summary>Starts investigating a report (<c>Reported → Investigation</c>).</summary>
    [HttpPost("{id:guid}/investigate")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> StartInvestigation(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new StartReportInvestigationCommand(id), cancellationToken));

    /// <summary>
    /// Takes a moderation action on the reported item and moves the report to <c>ActionTaken</c>.
    /// Only allowed while the report is under investigation.
    /// </summary>
    [HttpPost("{id:guid}/resolve")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Resolve(
        Guid id,
        [FromBody] ResolveReportRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ResolveReportCommand(id, request.Action), cancellationToken));

    /// <summary>Records the outcome of an action and closes the report (<c>ActionTaken → Resolved</c>).</summary>
    [HttpPost("{id:guid}/outcome")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RecordOutcome(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new RecordReportOutcomeCommand(id), cancellationToken));

    /// <summary>Dismisses a report that is under investigation without any action (<c>Investigation → Resolved</c>).</summary>
    [HttpPost("{id:guid}/dismiss")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Dismiss(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new DismissReportCommand(id), cancellationToken));
}
