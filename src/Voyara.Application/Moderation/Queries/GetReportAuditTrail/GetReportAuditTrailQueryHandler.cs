using MediatR;
using Voyara.Application.Moderation.DTOs;
using Voyara.Domain.Repositories.Moderation;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Moderation.Queries.GetReportAuditTrail;

/// <summary>Handles <see cref="GetReportAuditTrailQuery"/>.</summary>
public sealed class GetReportAuditTrailQueryHandler
    : IRequestHandler<GetReportAuditTrailQuery, Result<IReadOnlyList<AuditLogResponse>>>
{
    private readonly IReportRepository _reports;
    private readonly IAuditLogRepository _auditLogs;

    /// <summary>Creates the handler.</summary>
    public GetReportAuditTrailQueryHandler(IReportRepository reports, IAuditLogRepository auditLogs)
    {
        _reports = reports;
        _auditLogs = auditLogs;
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AuditLogResponse>>> Handle(
        GetReportAuditTrailQuery request,
        CancellationToken cancellationToken)
    {
        var report = await _reports.GetByIdAsync(request.ReportId, cancellationToken);
        if (report is null)
        {
            return Result.Failure<IReadOnlyList<AuditLogResponse>>(
                Error.NotFound("Report.NotFound", $"Report '{request.ReportId}' was not found."));
        }

        var entries = await _auditLogs.GetByTargetAsync(
            ModerationAudit.ReportTarget,
            report.Id.ToString(),
            cancellationToken);

        // The repository returns newest first; a history reads oldest first.
        var trail = entries
            .OrderBy(entry => entry.Timestamp)
            .ThenBy(entry => entry.Id)
            .Select(AuditLogResponse.FromEntity)
            .ToList();

        return Result.Success<IReadOnlyList<AuditLogResponse>>(trail);
    }
}
