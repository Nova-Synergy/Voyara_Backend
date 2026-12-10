using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;
using Voyara.Application.Moderation.DTOs;

namespace Voyara.Application.Moderation.Queries.GetAuditLogs;

/// <summary>
/// Lists the moderation audit entries, newest first, with optional filters and paging (F29-06).
/// Every filter is optional and the filters combine with AND.
/// </summary>
/// <param name="ActorId">Only entries performed by this user.</param>
/// <param name="TargetType">Only entries about this kind of item (<c>Report</c>, <c>Review</c>, <c>User</c>...).</param>
/// <param name="TargetId">Only entries about this item.</param>
/// <param name="Action">Only entries with this exact action name.</param>
/// <param name="From">Only entries at or after this moment.</param>
/// <param name="To">Only entries at or before this moment.</param>
/// <param name="Page">One-based page number.</param>
/// <param name="PageSize">Items per page (1 to 100).</param>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetAuditLogsQuery(
    Guid? ActorId = null,
    string? TargetType = null,
    string? TargetId = null,
    string? Action = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    int Page = 1,
    int PageSize = 20) : IQuery<PagedResult<AuditLogResponse>>;
