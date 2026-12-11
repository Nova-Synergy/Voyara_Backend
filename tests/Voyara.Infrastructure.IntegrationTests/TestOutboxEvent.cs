using Voyara.SharedKernel.Events;

namespace Voyara.Infrastructure.IntegrationTests;

/// <summary>Domain event used as outbox payload in the SQL Server concurrency tests.</summary>
public sealed record TestOutboxEvent(Guid EventId, DateTimeOffset OccurredOn) : IDomainEvent;
