using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Entities.Notifications;
using Voyara.Domain.Repositories.Notifications;
using Voyara.Domain.ValueObjects;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Notifications.Commands.SendNotification;

public sealed class SendNotificationCommandHandler
    : IRequestHandler<SendNotificationCommand, Result<Guid>>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationPreferenceRepository _preferenceRepository;
    private readonly IEnumerable<INotificationChannel> _channels;
    private readonly IUnitOfWork _unitOfWork;

    public SendNotificationCommandHandler(
        INotificationRepository notificationRepository,
        INotificationPreferenceRepository preferenceRepository,
        IEnumerable<INotificationChannel> channels,
        IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _preferenceRepository = preferenceRepository;
        _channels = channels;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(
        SendNotificationCommand request,
        CancellationToken cancellationToken)
    {
        var preference = await _preferenceRepository.GetAsync(
            request.UserId,
            request.Type,
            request.Channel,
            cancellationToken);

        if (preference is not null && !preference.IsEnabled)
        {
            return Result.Failure<Guid>(
                Error.Conflict(
                    "Notification.DisabledByPreference",
                    "The user has disabled this notification type for the selected channel."));
        }

        var messageResult = NotificationMessage.Create(request.Title, request.Body);
        if (messageResult.IsFailure)
        {
            return Result.Failure<Guid>(messageResult.Error);
        }

        var notificationResult = Notification.Create(
            request.UserId,
            request.Type,
            request.Channel,
            messageResult.Value,
            request.PayloadJson);

        if (notificationResult.IsFailure)
        {
            return Result.Failure<Guid>(notificationResult.Error);
        }

        var notification = notificationResult.Value;

        _notificationRepository.Add(notification);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var deliveryChannel = _channels.FirstOrDefault(c =>
            string.Equals(c.Channel, request.Channel.ToString(), StringComparison.OrdinalIgnoreCase));

        if (deliveryChannel is not null)
        {
            await deliveryChannel.SendAsync(
                request.Recipient,
                notification.Title,
                notification.Body,
                cancellationToken);
        }

        return notification.Id;
    }
}