using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Voyara.Infrastructure.Persistence.Outbox;
using Voyara.SharedKernel.Entities;

namespace Voyara.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Serializes domain events collected on aggregate roots into <see cref="OutboxMessage"/> rows
/// within the same transaction. Clears events from aggregates only after the save succeeds.
/// </summary>
public sealed class OutboxInterceptor : SaveChangesInterceptor
{
    private readonly List<AggregateRoot> _pendingAggregates = [];

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        QueueDomainEvents(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        QueueDomainEvents(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        ClearPendingEvents();
        return base.SavedChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        ClearPendingEvents();
        return base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    /// <inheritdoc />
    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        _pendingAggregates.Clear();
        base.SaveChangesFailed(eventData);
    }

    /// <inheritdoc />
    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        _pendingAggregates.Clear();
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void QueueDomainEvents(DbContext? context)
    {
        _pendingAggregates.Clear();

        if (context is null)
        {
            return;
        }

        var aggregatesWithEvents = context.ChangeTracker
            .Entries<AggregateRoot>()
            .Where(entry => entry.Entity.DomainEvents.Count > 0)
            .Select(entry => entry.Entity)
            .ToList();

        var messages = aggregatesWithEvents
            .SelectMany(aggregate => aggregate.DomainEvents.Select(domainEvent => new OutboxMessage
            {
                Id = Guid.NewGuid(),
                OccurredOn = domainEvent.OccurredOn,
                Type = domainEvent.GetType().AssemblyQualifiedName
                    ?? domainEvent.GetType().FullName!,
                Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType())
            }))
            .ToList();

        if (messages.Count > 0)
        {
            context.Set<OutboxMessage>().AddRange(messages);
            _pendingAggregates.AddRange(aggregatesWithEvents);
        }
    }

    private void ClearPendingEvents()
    {
        foreach (var aggregate in _pendingAggregates)
        {
            aggregate.ClearDomainEvents();
        }

        _pendingAggregates.Clear();
    }
}
