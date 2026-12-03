using FluentValidation;
using Voyara.Domain.ValueObjects;

namespace Voyara.Application.Notifications.Commands.SendNotification;

public sealed class SendNotificationCommandValidator
    : AbstractValidator<SendNotificationCommand>
{
    public SendNotificationCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Recipient).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(NotificationMessage.MaxTitleLength);
        RuleFor(x => x.Body).NotEmpty().MaximumLength(NotificationMessage.MaxBodyLength);
    }
}