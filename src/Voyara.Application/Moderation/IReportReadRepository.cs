using Voyara.Application.DTOs;
using Voyara.Application.Moderation.DTOs;
using Voyara.Domain.Enums;

namespace Voyara.Application.Moderation;

/// <summary>Filters of the moderation queue. A <c>null</c> value means "do not filter on this".</summary>
/// <param name="Status">Workflow status of the report.</param>
/// <param name="TargetType">Kind of reported item.</param>
/// <param name="TargetId">The specific reported item.</param>
/// <param name="ReporterId">The user who filed the report.</param>
/// <param name="Reason">Text contained in the report reason.</param>
/// <param name="ActionTaken">Moderation action that was taken.</param>
/// <param name="ResolvedBy">Admin who closed the report.</param>
/// <param name="CreatedFrom">Reports filed at or after this moment.</param>
/// <param name="CreatedTo">Reports filed at or before this moment.</param>
/// <param name="OldestFirst">Oldest reports first (queue order); newest first otherwise.</param>
public sealed record ReportSearchCriteria(
    ReportStatus? Status,
    ReportTargetType? TargetType,
    Guid? TargetId,
    Guid? ReporterId,
    string? Reason,
    ModerationAction? ActionTaken,
    Guid? ResolvedBy,
    DateTimeOffset? CreatedFrom,
    DateTimeOffset? CreatedTo,
    bool OldestFirst);

/// <summary>Read side of the reports: filtered, paged listing for the moderation queue.</summary>
public interface IReportReadRepository
{
    /// <summary>Returns one page of the reports matching the criteria.</summary>
    Task<PagedResult<ReportResponse>> SearchAsync(
        ReportSearchCriteria criteria,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
