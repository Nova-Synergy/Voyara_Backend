using MediatR;
using Voyara.Application.Abstractions.Events;
using Voyara.Domain.Events.Moderation;
using Voyara.Domain.Repositories.Moderation;

namespace Voyara.Application.Moderation.EventHandlers;

/// <summary>
/// Records the first step of a report's history: who filed it, against what and why.
/// </summary>
public sealed class ReportFiledEventHandler
    : INotificationHandler<DomainEventNotification<ReportFiledDomainEvent>>
{
    private readonly IAuditLogRepository _auditLogRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReportFiledEventHandler"/> class.
    /// </summary>
    /// <param name="auditLogRepository">The repository used to persist audit entries.</param>
    public ReportFiledEventHandler(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    /// <summary>
    /// Handles the <see cref="ReportFiledDomainEvent"/> by adding a <c>ReportFiled</c> audit entry on the report.
    /// </summary>
    /// <param name="notification">The wrapped domain event.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A completed task; the entry is saved by the outbox processor's unit of work.</returns>
    public Task Handle(
        DomainEventNotification<ReportFiledDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        _auditLogRepository.Add(ModerationAudit.Create(
            domainEvent.ReporterId,
            "ReportFiled",
            ModerationAudit.ReportTarget,
            domainEvent.ReportId,
            new
            {
                domainEvent.EventId,
                TargetType = domainEvent.TargetType.ToString(),
                domainEvent.TargetId,
                domainEvent.Reason
            },
            domainEvent.OccurredOn));

        return Task.CompletedTask;
    }
}
