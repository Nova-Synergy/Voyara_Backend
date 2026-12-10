using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Notifications.Queries.GetMyNotifications;

public sealed record GetMyNotificationsQuery(
    int Page = 0,
    int PageSize = 20,
    bool? IsRead = null) : IQuery<PagedResult<NotificationResponse>>;