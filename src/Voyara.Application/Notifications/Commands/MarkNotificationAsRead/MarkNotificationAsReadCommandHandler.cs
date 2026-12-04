using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Repositories.Notifications;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Notifications.Commands.MarkNotificationAsRead;

public sealed class MarkNotificationAsReadCommandHandler
    : IRequestHandler<MarkNotificationAsReadCommand, Result>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public MarkNotificationAsReadCommandHandler(
        INotificationRepository notificationRepository,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        MarkNotificationAsReadCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is null)
        {
            return Result.Failure(
                Error.Validation("Auth.Unauthorized", "User is not authenticated."));
        }

        var notification = await _notificationRepository.GetByIdAsync(
            request.NotificationId,
            cancellationToken);

        if (notification is null || notification.UserId != _currentUser.UserId.Value)
        {
            return Result.Failure(
                Error.NotFound(
                    "Notification.NotFound",
                    $"Notification with ID '{request.NotificationId}' was not found."));
        }

        notification.MarkRead();
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}