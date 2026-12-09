using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Repositories.Notifications;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Notifications.Commands.MarkAllNotificationsAsRead;

public sealed class MarkAllNotificationsAsReadCommandHandler
    : IRequestHandler<MarkAllNotificationsAsReadCommand, Result>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public MarkAllNotificationsAsReadCommandHandler(
        INotificationRepository notificationRepository,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        MarkAllNotificationsAsReadCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is null)
        {
            return Result.Failure(
                Error.Validation("Auth.Unauthorized", "User is not authenticated."));
        }

        var unreadNotifications = await _notificationRepository.GetUnreadByUserAsync(
            _currentUser.UserId.Value,
            cancellationToken);

        foreach (var notification in unreadNotifications)
        {
            notification.MarkRead();
        }

        if (unreadNotifications.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}