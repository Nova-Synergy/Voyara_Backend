using MediatR;
using Voyara.Application.DTOs;
using Voyara.Application.Moderation.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Moderation.Queries.GetAuditLogs;

/// <summary>Handles <see cref="GetAuditLogsQuery"/>.</summary>
public sealed class GetAuditLogsQueryHandler
    : IRequestHandler<GetAuditLogsQuery, Result<PagedResult<AuditLogResponse>>>
{
    private readonly IAuditLogReadRepository _auditLogs;

    /// <summary>Creates the handler.</summary>
    public GetAuditLogsQueryHandler(IAuditLogReadRepository auditLogs) => _auditLogs = auditLogs;

    /// <inheritdoc />
    public async Task<Result<PagedResult<AuditLogResponse>>> Handle(
        GetAuditLogsQuery request,
        CancellationToken cancellationToken)
    {
        var criteria = new AuditLogSearchCriteria(
            request.ActorId,
            Normalize(request.TargetType),
            Normalize(request.TargetId),
            Normalize(request.Action),
            request.From,
            request.To);

        return await _auditLogs.SearchAsync(
            criteria,
            Math.Max(1, request.Page),
            Math.Clamp(request.PageSize, 1, 100),
            cancellationToken);
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
