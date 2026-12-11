using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs;
using Voyara.Domain.Repositories.Notifications;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Notifications.Queries.GetMyNotifications;

public sealed class GetMyNotificationsQueryHandler
    : IRequestHandler<GetMyNotificationsQuery, Result<PagedResult<NotificationResponse>>>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ICurrentUser _currentUser;

    public GetMyNotificationsQueryHandler(
        INotificationRepository notificationRepository,
        ICurrentUser currentUser)
    {
        _notificationRepository = notificationRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<PagedResult<NotificationResponse>>> Handle(
        GetMyNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is null)
        {
            return Result.Failure<PagedResult<NotificationResponse>>(
                Error.Validation("Auth.Unauthorized", "User is not authenticated."));
        }

        var page = Math.Max(0, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (items, totalCount) = await _notificationRepository.GetPagedByUserAsync(
            _currentUser.UserId.Value,
            page,
            pageSize,
            request.IsRead,
            cancellationToken);

        var responses = items
            .Select(n => new NotificationResponse(
                n.Id,
                n.Type,
                n.Title,
                n.Body,
                n.Channel,
                n.IsRead,
                n.Payload?.ToString(),
                n.CreatedAt ?? DateTimeOffset.UtcNow))
            .ToList();

        return new PagedResult<NotificationResponse>(
            responses,
            totalCount,
            page,
            pageSize);
    }
}