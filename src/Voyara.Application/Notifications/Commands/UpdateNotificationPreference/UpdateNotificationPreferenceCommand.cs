using Voyara.Application.Abstractions.Messaging;
using Voyara.Domain.Enums;

namespace Voyara.Application.Notifications.Commands.UpdateNotificationPreference;

public sealed record UpdateNotificationPreferenceCommand(
    NotificationType Type,
    NotificationChannel Channel,
    bool IsEnabled) : ICommand;