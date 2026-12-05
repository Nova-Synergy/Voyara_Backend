using System.Text.Json;
using MediatR;
using Voyara.Application.Abstractions.Events;
using Voyara.Domain.Entities.Notifications;
using Voyara.Domain.Enums;
using Voyara.Domain.Events.Moderation;
using Voyara.Domain.Repositories.Notifications;
using Voyara.Domain.ValueObjects;

namespace Voyara.Application.Moderation.EventHandlers;

/// <summary>
/// Tells the reporter, with an in-app notification, that their report was reviewed and closed.
/// The wording does not reveal which moderation action was taken. The notification is skipped when the
/// reporter turned off <see cref="NotificationType.ReportResolved"/> notifications.
/// </summary>
public sealed class ReportResolvedNotificationEventHandler
    : INotificationHandler<DomainEventNotification<ReportResolvedDomainEvent>>
{
    private readonly INotificationRepository _notifications;
    private readonly INotificationPreferenceRepository _preferences;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReportResolvedNotificationEventHandler"/> class.
    /// </summary>
    /// <param name="notifications">The repository used to persist the notification.</param>
    /// <param name="preferences">The repository used to honour the reporter's notification preferences.</param>
    public ReportResolvedNotificationEventHandler(
        INotificationRepository notifications,
        INotificationPreferenceRepository preferences)
    {
        _notifications = notifications;
        _preferences = preferences;
    }

    /// <summary>
    /// Handles the <see cref="ReportResolvedDomainEvent"/> by adding the notification for the reporter.
    /// </summary>
    /// <param name="notification">The wrapped domain event.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that completes when the notification has been added to the unit of work.</returns>
    public async Task Handle(
        DomainEventNotification<ReportResolvedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        var preference = await _preferences.GetAsync(
            domainEvent.ReporterId,
            NotificationType.ReportResolved,
            NotificationChannel.InApp,
            cancellationToken);

        if (preference is { IsEnabled: false })
        {
            return;
        }

        var actionTaken = domainEvent.ActionTaken.HasValue;

        var message = NotificationMessage.Create(
            "Your report has been reviewed",
            actionTaken
                ? "Thank you for your report. We reviewed it and took action."
                : "Thank you for your report. We reviewed it and found no violation of our guidelines.");

        if (message.IsFailure)
        {
            throw new InvalidOperationException(
                $"Could not create the report resolution notification: {message.Error}");
        }

        var created = Notification.Create(
            domainEvent.ReporterId,
            NotificationType.ReportResolved,
            NotificationChannel.InApp,
            message.Value,
            JsonSerializer.Serialize(new
            {
                domainEvent.ReportId,
                Outcome = actionTaken ? "ActionTaken" : "Dismissed"
            }));

        if (created.IsFailure)
        {
            throw new InvalidOperationException(
                $"Could not create the report resolution notification: {created.Error}");
        }

        _notifications.Add(created.Value);
    }
}
