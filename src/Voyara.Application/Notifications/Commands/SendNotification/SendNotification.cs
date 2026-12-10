using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Domain.Enums;

namespace Voyara.Application.Notifications.Commands.SendNotification;

[AuthorizeRequest(Roles.Admin)]
public sealed record SendNotificationCommand(
    Guid UserId,
    string Recipient,
    NotificationType Type,
    NotificationChannel Channel,
    string Title,
    string Body,
    string? PayloadJson = null) : ICommand<Guid>;