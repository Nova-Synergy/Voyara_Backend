using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Notifications.Commands.MarkNotificationAsRead;

public sealed record MarkNotificationAsReadCommand(Guid NotificationId) : ICommand;