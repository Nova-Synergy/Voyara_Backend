using Voyara.Application.DTOs;
using Voyara.Application.Moderation.DTOs;

namespace Voyara.Application.Moderation;

/// <summary>Filters of the audit log listing. A <c>null</c> value means "do not filter on this".</summary>
/// <param name="ActorId">The user (admin or reporter) who performed the action.</param>
/// <param name="TargetType">Kind of the affected item, for example <c>Report</c>, <c>Review</c> or <c>User</c>.</param>
/// <param name="TargetId">Identifier of the affected item.</param>
/// <param name="Action">Exact action name, for example <c>Moderation.Warn</c> or <c>ReportDismissed</c>.</param>
/// <param name="From">Entries at or after this moment.</param>
/// <param name="To">Entries at or before this moment.</param>
public sealed record AuditLogSearchCriteria(
    Guid? ActorId,
    string? TargetType,
    string? TargetId,
    string? Action,
    DateTimeOffset? From,
    DateTimeOffset? To);

/// <summary>Read side of the audit log: filtered, paged listing, newest first.</summary>
public interface IAuditLogReadRepository
{
    /// <summary>Returns one page of the audit entries matching the criteria.</summary>
    Task<PagedResult<AuditLogResponse>> SearchAsync(
        AuditLogSearchCriteria criteria,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
