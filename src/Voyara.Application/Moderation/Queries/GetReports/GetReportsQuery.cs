using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;
using Voyara.Application.Moderation.DTOs;
using Voyara.Domain.Enums;

namespace Voyara.Application.Moderation.Queries.GetReports;

/// <summary>
/// Lists the moderation reports for the admin queue with optional filters and paging (F29-02).
/// Every filter is optional and the filters combine with AND.
/// </summary>
/// <param name="Status">Only reports in this workflow status.</param>
/// <param name="TargetType">Only reports about this kind of item.</param>
/// <param name="TargetId">Only reports about this specific item.</param>
/// <param name="ReporterId">Only reports filed by this user.</param>
/// <param name="Reason">Only reports whose reason contains this text.</param>
/// <param name="ActionTaken">Only reports closed with this moderation action.</param>
/// <param name="ResolvedBy">Only reports closed by this admin.</param>
/// <param name="CreatedFrom">Only reports filed at or after this moment.</param>
/// <param name="CreatedTo">Only reports filed at or before this moment.</param>
/// <param name="OldestFirst">Oldest first (queue order). The default is newest first.</param>
/// <param name="Page">One-based page number.</param>
/// <param name="PageSize">Items per page (1 to 100).</param>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetReportsQuery(
    ReportStatus? Status = null,
    ReportTargetType? TargetType = null,
    Guid? TargetId = null,
    Guid? ReporterId = null,
    string? Reason = null,
    ModerationAction? ActionTaken = null,
    Guid? ResolvedBy = null,
    DateTimeOffset? CreatedFrom = null,
    DateTimeOffset? CreatedTo = null,
    bool OldestFirst = false,
    int Page = 1,
    int PageSize = 20) : IQuery<PagedResult<ReportResponse>>;
