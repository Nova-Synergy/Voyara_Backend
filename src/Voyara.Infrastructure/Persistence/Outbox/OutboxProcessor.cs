using System.Data;
using System.Text.Json;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Events;
using Voyara.SharedKernel.Events;

namespace Voyara.Infrastructure.Persistence.Outbox;

/// <summary>
/// Atomically claims pending outbox messages under a short-lived lease, publishes them as
/// <see cref="DomainEventNotification{TEvent}"/> via MediatR's <see cref="IPublisher"/>, and
/// records processing/retry state. The claim is a single database statement guarded by
/// SQL Server update locks, so multiple worker replicas can poll concurrently without ever
/// claiming the same message. A message whose claim lease expires (worker crash, shutdown)
/// becomes claimable again for recovery.
/// </summary>
public sealed class OutboxProcessor : IOutboxProcessor
{
    public const int MaxAttempts = 10;

    /// <summary>
    /// How long a claim stays valid while its owner publishes the message. Handlers run
    /// in-process against this same database, so they complete far within the lease; the
    /// lease only needs to cover a slow handler, after which another worker may reclaim
    /// and redeliver the message (at-least-once) while the stale owner's completion is
    /// rejected by the owner guard and its handler writes are rolled back.
    /// </summary>
    public static readonly TimeSpan ClaimLease = TimeSpan.FromMinutes(2);

    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromHours(1);
    private const int MaxErrorLength = 2000;

    // Single-statement atomic claim. The candidate CTE takes update locks with READPAST so
    // concurrent claimers skip rows already locked by an in-flight claim instead of blocking;
    // the UPDATE re-checks eligibility on the target rows under the exclusive lock, so a row
    // claimed after the CTE snapshot can never be claimed twice. SYSUTCDATETIME() keeps every
    // worker on the database server's clock regardless of local clock skew. Attempts is
    // incremented by the claim itself, which also bounds crash-looping deliveries: a message
    // whose worker keeps dying is dead-lettered after MaxAttempts claims instead of looping
    // forever.
    private const string ClaimSql = """
        ;WITH due AS (
            SELECT TOP (@BatchSize) Id
            FROM dbo.outbox_messages WITH (UPDLOCK, READPAST)
            WHERE ProcessedAt IS NULL
              AND Attempts < @MaxAttempts
              AND (NextRetryAt IS NULL OR NextRetryAt <= SYSUTCDATETIME())
              AND (ClaimedUntil IS NULL OR ClaimedUntil <= SYSUTCDATETIME())
            ORDER BY OccurredOn
        )
        UPDATE m
        SET ClaimedBy = @WorkerId,
            ClaimedUntil = DATEADD(minute, @LeaseMinutes, SYSUTCDATETIME()),
            Attempts = m.Attempts + 1
        OUTPUT INSERTED.Id, INSERTED.Type, INSERTED.Payload, INSERTED.Attempts
        FROM dbo.outbox_messages AS m
        INNER JOIN due ON due.Id = m.Id
        WHERE m.ProcessedAt IS NULL
          AND m.Attempts < @MaxAttempts
          AND (m.NextRetryAt IS NULL OR m.NextRetryAt <= SYSUTCDATETIME())
          AND (m.ClaimedUntil IS NULL OR m.ClaimedUntil <= SYSUTCDATETIME());
        """;

    // A worker can crash after taking the final allowed claim. Such a row is no longer
    // eligible for ClaimSql, so finalize it once its lease expires instead of leaving it
    // indefinitely pending without a recorded dead-letter reason.
    private const string DeadLetterExhaustedSql = """
        UPDATE dbo.outbox_messages
        SET Error = COALESCE(Error, N'Maximum delivery attempts reached after the worker claim expired.'),
            NextRetryAt = NULL,
            ClaimedBy = NULL,
            ClaimedUntil = NULL
        WHERE ProcessedAt IS NULL
          AND Attempts >= @MaxAttempts
          AND (ClaimedUntil IS NULL OR ClaimedUntil <= SYSUTCDATETIME());
        """;

    // Owner-guarded state transitions: they only apply while this worker still owns the
    // lease. If the lease expired and another worker reclaimed the message, these affect
    // zero rows and the stale owner's work is discarded instead of corrupting state.
    private const string CompleteSql = """
        UPDATE dbo.outbox_messages
        SET ProcessedAt = @ProcessedAt,
            Error = NULL,
            ClaimedBy = NULL,
            ClaimedUntil = NULL
        WHERE Id = @Id
          AND ClaimedBy = @WorkerId
          AND ProcessedAt IS NULL;
        """;

    private const string FailSql = """
        UPDATE dbo.outbox_messages
        SET Error = @Error,
            NextRetryAt = @NextRetryAt,
            ClaimedBy = NULL,
            ClaimedUntil = NULL
        WHERE Id = @Id
          AND ClaimedBy = @WorkerId
          AND ProcessedAt IS NULL;
        """;

    private const string ReleaseSql = """
        UPDATE dbo.outbox_messages
        SET ClaimedBy = NULL,
            ClaimedUntil = NULL
        WHERE Id = @Id
          AND ClaimedBy = @WorkerId
          AND ProcessedAt IS NULL;
        """;

    private readonly VoyaraDbContext _dbContext;
    private readonly IPublisher _publisher;
    private readonly ILogger<OutboxProcessor> _logger;

    /// <summary>Creates the processor.</summary>
    public OutboxProcessor(VoyaraDbContext dbContext, IPublisher publisher, ILogger<OutboxProcessor> logger)
    {
        _dbContext = dbContext;
        _publisher = publisher;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<int> ProcessPendingAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        if (batchSize <= 0)
        {
            return 0;
        }

        var workerId = Guid.NewGuid();
        await _dbContext.Database.ExecuteSqlRawAsync(
            DeadLetterExhaustedSql,
            new object[]
            {
                new SqlParameter("@MaxAttempts", SqlDbType.Int) { Value = MaxAttempts }
            },
            cancellationToken);
        var claimed = await ClaimBatchAsync(workerId, batchSize, cancellationToken);

        var published = 0;

        foreach (var message in claimed)
        {
            try
            {
                // Publishing happens outside any database transaction: the claim is already
                // committed, and no locks are held while handlers execute.
                await PublishAsync(message, cancellationToken);

                if (await CompleteAsync(message, workerId, cancellationToken))
                {
                    published++;
                }
            }
            catch (OperationCanceledException)
            {
                _dbContext.ChangeTracker.Clear();
                await ReleaseClaimBestEffortAsync(message.Id, workerId);
                throw;
            }
            catch (Exception ex)
            {
                await RecordFailureAsync(message, workerId, ex, cancellationToken);
            }
        }

        return published;
    }

    private async Task<List<ClaimedMessage>> ClaimBatchAsync(
        Guid workerId,
        int batchSize,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Database
            .SqlQueryRaw<ClaimedMessage>(
                ClaimSql,
                new SqlParameter("@BatchSize", SqlDbType.Int) { Value = batchSize },
                new SqlParameter("@MaxAttempts", SqlDbType.Int) { Value = MaxAttempts },
                new SqlParameter("@WorkerId", SqlDbType.UniqueIdentifier) { Value = workerId },
                new SqlParameter("@LeaseMinutes", SqlDbType.Int)
                {
                    Value = (int)Math.Ceiling(ClaimLease.TotalMinutes)
                })
            .ToListAsync(cancellationToken);
    }

    private async Task<bool> CompleteAsync(
        ClaimedMessage message,
        Guid workerId,
        CancellationToken cancellationToken)
    {
        // Handler writes (tracked on this context) and the processed marker commit in one
        // short transaction. If the lease was lost meanwhile, the guarded update affects
        // zero rows and the handler writes roll back with it instead of duplicating
        // side effects that the new owner will produce on redelivery.
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);

            var updated = await _dbContext.Database.ExecuteSqlRawAsync(
                CompleteSql,
                new object[]
                {
                    new SqlParameter("@Id", SqlDbType.UniqueIdentifier) { Value = message.Id },
                    new SqlParameter("@WorkerId", SqlDbType.UniqueIdentifier) { Value = workerId },
                    new SqlParameter("@ProcessedAt", SqlDbType.DateTimeOffset)
                    {
                        Value = DateTimeOffset.UtcNow
                    }
                },
                cancellationToken);

            if (updated == 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                _dbContext.ChangeTracker.Clear();
                _logger.LogWarning(
                    "Outbox message {OutboxMessageId} completion was rejected because its claim lease is no longer owned by worker {WorkerId}; handler writes were rolled back.",
                    message.Id,
                    workerId);
                return false;
            }

            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            _dbContext.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task RecordFailureAsync(
        ClaimedMessage message,
        Guid workerId,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Discard any partial handler writes so a failed publish persists nothing but the
        // retry state below.
        _dbContext.ChangeTracker.Clear();

        var deadLettered = message.Attempts >= MaxAttempts;
        DateTimeOffset? nextRetryAt = deadLettered
            ? null
            : DateTimeOffset.UtcNow.Add(
                TimeSpan.FromSeconds(Math.Min(Math.Pow(2, message.Attempts), MaxRetryDelay.TotalSeconds)));

        var error = exception.Message;
        if (error.Length > MaxErrorLength)
        {
            error = error[..MaxErrorLength];
        }

        var updated = await _dbContext.Database.ExecuteSqlRawAsync(
            FailSql,
            new object[]
            {
                new SqlParameter("@Id", SqlDbType.UniqueIdentifier) { Value = message.Id },
                new SqlParameter("@WorkerId", SqlDbType.UniqueIdentifier) { Value = workerId },
                new SqlParameter("@Error", SqlDbType.NVarChar, MaxErrorLength) { Value = error },
                new SqlParameter("@NextRetryAt", SqlDbType.DateTimeOffset)
                {
                    Value = (object?)nextRetryAt ?? DBNull.Value
                }
            },
            cancellationToken);

        if (updated == 0)
        {
            _logger.LogWarning(
                "Outbox message {OutboxMessageId} failure was not recorded because its claim lease is no longer owned by worker {WorkerId}.",
                message.Id,
                workerId);
            return;
        }

        if (deadLettered)
        {
            _logger.LogCritical(
                exception,
                "Outbox message {OutboxMessageId} exceeded maximum retry attempts ({MaxAttempts}) and has been dead-lettered.",
                message.Id,
                MaxAttempts);
        }
        else
        {
            _logger.LogError(exception, "Failed to publish outbox message {OutboxMessageId}", message.Id);
        }
    }

    private async Task ReleaseClaimBestEffortAsync(Guid messageId, Guid workerId)
    {
        try
        {
            await _dbContext.Database.ExecuteSqlRawAsync(
                ReleaseSql,
                new object[]
                {
                    new SqlParameter("@Id", SqlDbType.UniqueIdentifier) { Value = messageId },
                    new SqlParameter("@WorkerId", SqlDbType.UniqueIdentifier) { Value = workerId }
                },
                CancellationToken.None);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Failed to release the claim on outbox message {OutboxMessageId} after cancellation; it will be recovered when the lease expires.",
                messageId);
        }
    }

    private async Task PublishAsync(ClaimedMessage message, CancellationToken cancellationToken)
    {
        var eventType = Type.GetType(message.Type);
        if (eventType is null || !typeof(IDomainEvent).IsAssignableFrom(eventType))
        {
            throw new InvalidOperationException($"Unknown domain event type '{message.Type}'.");
        }

        var domainEvent = JsonSerializer.Deserialize(message.Payload, eventType) as IDomainEvent
            ?? throw new InvalidOperationException($"Outbox message {message.Id} has an empty payload.");

        var notificationType = typeof(DomainEventNotification<>).MakeGenericType(eventType);
        var notification = (INotification)Activator.CreateInstance(notificationType, domainEvent)!;

        await _publisher.Publish(notification, cancellationToken);
    }

    private sealed class ClaimedMessage
    {
        public Guid Id { get; set; }

        public string Type { get; set; } = string.Empty;

        public string Payload { get; set; } = string.Empty;

        public int Attempts { get; set; }
    }
}
