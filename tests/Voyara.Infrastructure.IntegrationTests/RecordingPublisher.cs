using System.Collections.Concurrent;
using MediatR;
using Voyara.SharedKernel.Events;

namespace Voyara.Infrastructure.IntegrationTests;

/// <summary>
/// Fake <see cref="IPublisher"/> standing in for MediatR handler dispatch. Counts how many
/// times each domain event was delivered and runs an optional per-test hook that can delay,
/// add handler side effects (audit rows), or throw, mirroring real notification handlers.
/// </summary>
public sealed class RecordingPublisher : IPublisher
{
    private readonly ConcurrentDictionary<Guid, int> _invocations = new();

    public RecordingPublisher(ConcurrentDictionary<Guid, int>? sharedInvocations = null)
    {
        if (sharedInvocations is not null)
        {
            _invocations = sharedInvocations;
        }
    }

    /// <summary>Optional hook invoked after the delivery is counted, before publish returns.</summary>
    public Func<Guid, CancellationToken, Task>? OnPublish { get; set; }

    public int InvocationCount(Guid eventId)
        => _invocations.TryGetValue(eventId, out var count) ? count : 0;

    public int TotalInvocations => _invocations.Values.Sum();

    /// <inheritdoc />
    public Task Publish<TResponse>(TResponse notification, CancellationToken cancellationToken = default)
        where TResponse : INotification
        => PublishCore(notification, cancellationToken);

    /// <inheritdoc />
    public Task Publish(object notification, CancellationToken cancellationToken = default)
        => PublishCore(notification, cancellationToken);

    private async Task PublishCore(object notification, CancellationToken cancellationToken)
    {
        var domainEvent = (IDomainEvent)notification.GetType()
            .GetProperty("DomainEvent")!
            .GetValue(notification)!;

        _invocations.AddOrIncrement(domainEvent.EventId);

        if (OnPublish is not null)
        {
            await OnPublish(domainEvent.EventId, cancellationToken);
        }
    }
}

internal static class ConcurrentDictionaryExtensions
{
    public static int AddOrIncrement(this ConcurrentDictionary<Guid, int> dictionary, Guid key)
    {
        var updated = dictionary.AddOrUpdate(key, 1, (_, current) => current + 1);
        return updated;
    }
}
