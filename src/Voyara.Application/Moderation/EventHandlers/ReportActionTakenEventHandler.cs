using MediatR;
using Voyara.Application.Abstractions.Events;
using Voyara.Domain.Events.Moderation;
using Voyara.Domain.Repositories.Moderation;

namespace Voyara.Application.Moderation.EventHandlers;

/// <summary>
/// Records the moderation audit entries when an admin takes an action on a report.
/// Two entries are written so the history can be read from either side: one on the moderated item
/// (<c>Moderation.Hide</c>, <c>Moderation.Warn</c>...) and one on the report (<c>ReportActionTaken</c>).
/// </summary>
public sealed class ReportActionTakenEventHandler
    : INotificationHandler<DomainEventNotification<ReportActionTakenDomainEvent>>
{
    private readonly IAuditLogRepository _auditLogRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReportActionTakenEventHandler"/> class.
    /// </summary>
    /// <param name="auditLogRepository">The repository used to persist audit entries.</param>
    public ReportActionTakenEventHandler(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    /// <summary>
    /// Handles the <see cref="ReportActionTakenDomainEvent"/> by adding the audit entries.
    /// </summary>
    /// <param name="notification">The wrapped domain event.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A completed task; the entries are saved by the outbox processor's unit of work.</returns>
    public Task Handle(
        DomainEventNotification<ReportActionTakenDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        var action = domainEvent.Action.ToString();

        // On the moderated item: what was done to it, why (the report) and by whom (the actor).
        _auditLogRepository.Add(ModerationAudit.Create(
            domainEvent.AdminId,
            $"Moderation.{action}",
            ModerationAudit.TargetTypeName(domainEvent.TargetType),
            domainEvent.TargetId,
            new
            {
                domainEvent.EventId,
                domainEvent.ReportId,
                Action = action
            },
            domainEvent.OccurredOn));

        // On the report: the step of its workflow.
        _auditLogRepository.Add(ModerationAudit.Create(
            domainEvent.AdminId,
            "ReportActionTaken",
            ModerationAudit.ReportTarget,
            domainEvent.ReportId,
            new
            {
                domainEvent.EventId,
                TargetType = domainEvent.TargetType.ToString(),
                domainEvent.TargetId,
                Action = action
            },
            domainEvent.OccurredOn));

        return Task.CompletedTask;
    }
}
