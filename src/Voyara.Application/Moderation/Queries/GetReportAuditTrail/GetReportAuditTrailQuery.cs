using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.Moderation.DTOs;

namespace Voyara.Application.Moderation.Queries.GetReportAuditTrail;

/// <summary>
/// Gets the full history of one report in chronological order: filed, investigation started,
/// action taken, resolved or dismissed, with who did each step and when (F29-06).
/// </summary>
/// <param name="ReportId">The report.</param>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetReportAuditTrailQuery(Guid ReportId) : IQuery<IReadOnlyList<AuditLogResponse>>;
