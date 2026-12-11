using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Voyara.Domain.Entities.Moderation;
using Voyara.Infrastructure.Persistence;
using Voyara.Infrastructure.Persistence.Outbox;
using Voyara.Infrastructure.Persistence.Repositories.Moderation;
using Xunit;

namespace Voyara.Infrastructure.IntegrationTests;

/// <summary>
/// SQL Server integration tests for the outbox lease-claim concurrency guarantees. Each
/// simulated worker gets its own <see cref="VoyaraDbContext"/> and processor against the
/// same database, exactly like separate Worker replicas sharing one database.
/// </summary>
[Collection("OutboxSqlServer")]
public sealed class OutboxConcurrencySqlServerTests
{
    private readonly OutboxSqlFixture _fixture;

    public OutboxConcurrencySqlServerTests(OutboxSqlFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task TwoWorkersClaimingSameEvent_PublishExactlyOnce()
    {
        SkipIfUnavailable();
        await ResetAsync();
        var seeded = await SeedAsync(1);
        var sharedInvocations = new ConcurrentDictionary<Guid, int>();

        await using var worker1 = CreateWorker(sharedInvocations, addAudit: true);
        await using var worker2 = CreateWorker(sharedInvocations, addAudit: true);

        // Slow publishing widens the race window: without atomic claiming both workers
        // would select the same row and both deliver it.
        foreach (var worker in new[] { worker1, worker2 })
        {
            var previous = worker.Publisher.OnPublish;
            worker.Publisher.OnPublish = async (eventId, cancellationToken) =>
            {
                await Task.Delay(300, cancellationToken);
                if (previous is not null)
                {
                    await previous(eventId, cancellationToken);
                }
            };
        }

        var results = await RunConcurrentlyAsync(2, async index =>
        {
            var worker = index == 0 ? worker1 : worker2;
            return await worker.Processor.ProcessPendingAsync(20);
        });

        Assert.Equal(1, results.Sum());
        Assert.Equal(1, worker1.Publisher.InvocationCount(seeded[0].EventId));
        Assert.Equal(1, await AuditCountAsync());

        var message = await GetMessageAsync(seeded[0].MessageId);
        Assert.NotNull(message.ProcessedAt);
        Assert.Null(message.ClaimedBy);
        Assert.Null(message.ClaimedUntil);
    }

    [Fact]
    public async Task ConcurrentWorkers_ProcessManyEvents_WithoutDuplicates()
    {
        SkipIfUnavailable();
        await ResetAsync();
        var seeded = await SeedAsync(40);
        var sharedInvocations = new ConcurrentDictionary<Guid, int>();
        var workers = Enumerable.Range(0, 4)
            .Select(_ => CreateWorker(sharedInvocations, addAudit: true))
            .ToArray();

        try
        {
            foreach (var worker in workers)
            {
                var previous = worker.Publisher.OnPublish;
                worker.Publisher.OnPublish = async (eventId, cancellationToken) =>
                {
                    await Task.Delay(10, cancellationToken);
                    if (previous is not null)
                    {
                        await previous(eventId, cancellationToken);
                    }
                };
            }

            // Small batches in a polling loop model the real Worker: workers repeatedly
            // contend for the next claim instead of one worker taking the whole backlog.
            var results = await RunConcurrentlyAsync(workers.Length, async index =>
            {
                var total = 0;
                int published;
                do
                {
                    published = await workers[index].Processor.ProcessPendingAsync(5);
                    total += published;
                }
                while (published > 0);

                return total;
            });

            Assert.Equal(40, results.Sum());
            Assert.All(seeded, message =>
                Assert.Equal(1, workers[0].Publisher.InvocationCount(message.EventId)));
            Assert.Equal(40, await AuditCountAsync());

            var messages = await GetAllMessagesAsync();
            Assert.All(messages, message =>
            {
                Assert.NotNull(message.ProcessedAt);
                Assert.Null(message.ClaimedBy);
                Assert.Null(message.ClaimedUntil);
            });
        }
        finally
        {
            foreach (var worker in workers)
            {
                await worker.DisposeAsync();
            }
        }
    }

    [Fact]
    public async Task Claim_IsInvisibleToOtherWorkers_WhileProcessing()
    {
        SkipIfUnavailable();
        await ResetAsync();
        var seeded = await SeedAsync(1);

        await using var worker1 = CreateWorker();
        await using var worker2 = CreateWorker();

        var publishEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releasePublish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        worker1.Publisher.OnPublish = async (_, cancellationToken) =>
        {
            publishEntered.TrySetResult();
            await releasePublish.Task.WaitAsync(cancellationToken);
        };

        var worker1Task = worker1.Processor.ProcessPendingAsync(20);
        await publishEntered.Task.WaitAsync(TimeSpan.FromSeconds(30));

        // While worker 1 is mid-publish, the committed claim must be visible: the row is
        // owned, and worker 2 cannot claim or deliver it.
        var inFlight = await GetMessageAsync(seeded[0].MessageId);
        Assert.NotNull(inFlight.ClaimedBy);
        Assert.NotNull(inFlight.ClaimedUntil);
        Assert.True(inFlight.ClaimedUntil > DateTimeOffset.UtcNow);
        Assert.Null(inFlight.ProcessedAt);

        var worker2Published = await worker2.Processor.ProcessPendingAsync(20);
        Assert.Equal(0, worker2Published);
        Assert.Equal(0, worker2.Publisher.TotalInvocations);

        releasePublish.TrySetResult();
        Assert.Equal(1, await worker1Task.WaitAsync(TimeSpan.FromSeconds(30)));
        Assert.Equal(1, worker1.Publisher.TotalInvocations);
    }

    [Fact]
    public async Task AbandonedClaim_IsRecoveredAfterLeaseExpiry()
    {
        SkipIfUnavailable();
        await ResetAsync();
        var seeded = await SeedAsync(1);

        // Simulate a worker that claimed the message and then crashed: the claim (and its
        // attempt increment) committed, but the message was never processed.
        await ExecuteRawAsync(
            """
            UPDATE dbo.outbox_messages
            SET ClaimedBy = @ClaimedBy,
                ClaimedUntil = DATEADD(minute, 2, SYSUTCDATETIME()),
                Attempts = 1
            WHERE Id = @Id;
            """,
            new SqlParameter("@ClaimedBy", Guid.NewGuid()),
            new SqlParameter("@Id", seeded[0].MessageId));

        await using var worker = CreateWorker();

        // The lease is still valid, so the message must not be stolen yet.
        Assert.Equal(0, await worker.Processor.ProcessPendingAsync(20));
        Assert.Equal(0, worker.Publisher.TotalInvocations);

        // Once the lease expires any worker recovers the abandoned claim.
        await ExecuteRawAsync(
            "UPDATE dbo.outbox_messages SET ClaimedUntil = DATEADD(minute, -1, SYSUTCDATETIME()) WHERE Id = @Id;",
            new SqlParameter("@Id", seeded[0].MessageId));

        Assert.Equal(1, await worker.Processor.ProcessPendingAsync(20));
        Assert.Equal(1, worker.Publisher.InvocationCount(seeded[0].EventId));

        var message = await GetMessageAsync(seeded[0].MessageId);
        Assert.NotNull(message.ProcessedAt);
        Assert.Equal(2, message.Attempts);
        Assert.Null(message.ClaimedBy);
        Assert.Null(message.ClaimedUntil);
    }

    [Fact]
    public async Task AbandonedFinalClaim_IsDeadLetteredAfterLeaseExpiry()
    {
        SkipIfUnavailable();
        await ResetAsync();
        var seeded = await SeedAsync(1);

        await ExecuteRawAsync(
            """
            UPDATE dbo.outbox_messages
            SET Attempts = @Attempts,
                ClaimedBy = @ClaimedBy,
                ClaimedUntil = DATEADD(minute, -1, SYSUTCDATETIME())
            WHERE Id = @Id;
            """,
            new SqlParameter("@Attempts", OutboxProcessor.MaxAttempts),
            new SqlParameter("@ClaimedBy", Guid.NewGuid()),
            new SqlParameter("@Id", seeded[0].MessageId));

        await using var worker = CreateWorker();

        Assert.Equal(0, await worker.Processor.ProcessPendingAsync(20));
        Assert.Equal(0, worker.Publisher.TotalInvocations);

        var deadLettered = await GetMessageAsync(seeded[0].MessageId);
        Assert.Equal(OutboxProcessor.MaxAttempts, deadLettered.Attempts);
        Assert.Null(deadLettered.ProcessedAt);
        Assert.Null(deadLettered.NextRetryAt);
        Assert.Null(deadLettered.ClaimedBy);
        Assert.Null(deadLettered.ClaimedUntil);
        Assert.Contains("claim expired", deadLettered.Error);

        Assert.Equal(0, await worker.Processor.ProcessPendingAsync(20));
        Assert.Equal(0, worker.Publisher.TotalInvocations);
    }

    [Fact]
    public async Task StaleOwnerCompletion_IsRejectedAfterLeaseReclaim()
    {
        SkipIfUnavailable();
        await ResetAsync();
        var seeded = await SeedAsync(1);
        var sharedInvocations = new ConcurrentDictionary<Guid, int>();

        await using var staleWorker = CreateWorker(sharedInvocations, addAudit: true);
        await using var reclaimingWorker = CreateWorker(sharedInvocations, addAudit: true);

        var stalePublishEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseStalePublish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var addAudit = staleWorker.Publisher.OnPublish!;
        staleWorker.Publisher.OnPublish = async (eventId, cancellationToken) =>
        {
            await addAudit(eventId, cancellationToken);
            stalePublishEntered.TrySetResult();
            await releaseStalePublish.Task.WaitAsync(cancellationToken);
        };

        var staleTask = staleWorker.Processor.ProcessPendingAsync(20);
        await stalePublishEntered.Task.WaitAsync(TimeSpan.FromSeconds(30));

        // The stale worker's lease expires while it is still publishing; another worker
        // reclaims the message and delivers it successfully.
        await ExecuteRawAsync(
            "UPDATE dbo.outbox_messages SET ClaimedUntil = DATEADD(minute, -1, SYSUTCDATETIME()) WHERE Id = @Id;",
            new SqlParameter("@Id", seeded[0].MessageId));
        Assert.Equal(1, await reclaimingWorker.Processor.ProcessPendingAsync(20));

        // The stale worker now tries to complete: its owner-guarded update must be
        // rejected and its handler writes (the audit row it added) rolled back, so the
        // audit record exists exactly once despite two deliveries.
        releaseStalePublish.TrySetResult();
        Assert.Equal(0, await staleTask.WaitAsync(TimeSpan.FromSeconds(30)));

        Assert.Equal(2, reclaimingWorker.Publisher.InvocationCount(seeded[0].EventId));
        Assert.Equal(1, await AuditCountAsync());

        var message = await GetMessageAsync(seeded[0].MessageId);
        Assert.NotNull(message.ProcessedAt);
        Assert.Null(message.ClaimedBy);
        Assert.Null(message.ClaimedUntil);
    }

    [Fact]
    public async Task FailedPublish_RollsBackHandlerWrites_ThenRetrySucceedsExactlyOnce()
    {
        SkipIfUnavailable();
        await ResetAsync();
        var seeded = await SeedAsync(1);

        await using var worker = CreateWorker();

        var repository = new AuditLogRepository(worker.Context);
        var failNextDelivery = true;
        worker.Publisher.OnPublish = (eventId, _) =>
        {
            // Handler adds its side effect, then fails: nothing of it may persist.
            repository.Add(AuditLog.Create(
                Guid.NewGuid(), "ReportResolved", "Report", eventId.ToString(), "{}",
                DateTimeOffset.UtcNow).Value);

            if (failNextDelivery)
            {
                throw new InvalidOperationException("handler exploded");
            }

            return Task.CompletedTask;
        };

        Assert.Equal(0, await worker.Processor.ProcessPendingAsync(20));
        Assert.Equal(0, await AuditCountAsync());

        var failed = await GetMessageAsync(seeded[0].MessageId);
        Assert.Null(failed.ProcessedAt);
        Assert.Equal(1, failed.Attempts);
        Assert.Contains("handler exploded", failed.Error);
        Assert.NotNull(failed.NextRetryAt);
        Assert.True(failed.NextRetryAt > DateTimeOffset.UtcNow);
        Assert.Null(failed.ClaimedBy);
        Assert.Null(failed.ClaimedUntil);

        // Not yet due: an immediate poll must not redeliver.
        Assert.Equal(0, await worker.Processor.ProcessPendingAsync(20));
        Assert.Equal(1, worker.Publisher.TotalInvocations);

        // Backoff elapsed and the handler is healthy again: exactly one committed delivery.
        failNextDelivery = false;
        await ExecuteRawAsync(
            "UPDATE dbo.outbox_messages SET NextRetryAt = NULL WHERE Id = @Id;",
            new SqlParameter("@Id", seeded[0].MessageId));

        Assert.Equal(1, await worker.Processor.ProcessPendingAsync(20));
        Assert.Equal(1, await AuditCountAsync());

        // Duplicate delivery guard: further polls never deliver a processed message again.
        Assert.Equal(0, await worker.Processor.ProcessPendingAsync(20));
        Assert.Equal(2, worker.Publisher.TotalInvocations);
        Assert.Equal(1, await AuditCountAsync());
    }

    [Fact]
    public async Task FailedPublish_DeadLettersAfterMaxAttempts()
    {
        SkipIfUnavailable();
        await ResetAsync();
        var seeded = await SeedAsync(1);

        await using var worker = CreateWorker();
        worker.Publisher.OnPublish = (_, _) => throw new InvalidOperationException("always fails");

        Assert.Equal(0, await worker.Processor.ProcessPendingAsync(20));

        var firstFailure = await GetMessageAsync(seeded[0].MessageId);
        Assert.Equal(1, firstFailure.Attempts);
        Assert.NotNull(firstFailure.NextRetryAt);
        Assert.True(
            firstFailure.NextRetryAt <= DateTimeOffset.UtcNow.AddSeconds(10),
            "First retry should use the existing exponential backoff (2^Attempts seconds).");

        // Drive the message to its final attempt.
        await ExecuteRawAsync(
            """
            UPDATE dbo.outbox_messages
            SET Attempts = @AttemptsBeforeLast,
                NextRetryAt = NULL
            WHERE Id = @Id;
            """,
            new SqlParameter("@AttemptsBeforeLast", OutboxProcessor.MaxAttempts - 1),
            new SqlParameter("@Id", seeded[0].MessageId));

        Assert.Equal(0, await worker.Processor.ProcessPendingAsync(20));
        Assert.Equal(2, worker.Publisher.TotalInvocations);

        var deadLettered = await GetMessageAsync(seeded[0].MessageId);
        Assert.Equal(OutboxProcessor.MaxAttempts, deadLettered.Attempts);
        Assert.Null(deadLettered.ProcessedAt);
        Assert.Null(deadLettered.NextRetryAt);
        Assert.Null(deadLettered.ClaimedBy);
        Assert.Null(deadLettered.ClaimedUntil);
        Assert.Contains("always fails", deadLettered.Error);

        // Dead-lettered messages are never claimed again, even when manually made "due".
        await ExecuteRawAsync(
            "UPDATE dbo.outbox_messages SET NextRetryAt = NULL WHERE Id = @Id;",
            new SqlParameter("@Id", seeded[0].MessageId));
        Assert.Equal(0, await worker.Processor.ProcessPendingAsync(20));
        Assert.Equal(2, worker.Publisher.TotalInvocations);
    }

    [Fact]
    public async Task SuccessfulPublish_RecordsConsistentTerminalState()
    {
        SkipIfUnavailable();
        await ResetAsync();
        var seeded = await SeedAsync(1);

        await using var worker = CreateWorker();

        var before = DateTimeOffset.UtcNow;
        Assert.Equal(1, await worker.Processor.ProcessPendingAsync(20));

        var message = await GetMessageAsync(seeded[0].MessageId);
        Assert.NotNull(message.ProcessedAt);
        Assert.True(message.ProcessedAt >= before.AddMinutes(-1));
        Assert.True(message.ProcessedAt <= DateTimeOffset.UtcNow.AddMinutes(1));
        Assert.Null(message.Error);
        Assert.Null(message.NextRetryAt);
        Assert.Null(message.ClaimedBy);
        Assert.Null(message.ClaimedUntil);
        Assert.Equal(1, message.Attempts);
    }

    private void SkipIfUnavailable()
    {
        if (!_fixture.Available)
        {
            // xUnit v2 surfaces SkipException.ForSkip as a skipped test.
            throw Xunit.Sdk.SkipException.ForSkip(_fixture.UnavailableReason);
        }
    }

    private VoyaraDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<VoyaraDbContext>()
            .UseSqlServer(_fixture.ConnectionString, sql => sql.UseNetTopologySuite())
            .Options;
        return new VoyaraDbContext(options);
    }

    private TestWorker CreateWorker(
        ConcurrentDictionary<Guid, int>? sharedInvocations = null,
        bool addAudit = false)
    {
        var context = CreateContext();
        var publisher = new RecordingPublisher(sharedInvocations);

        if (addAudit)
        {
            // Mirrors the real Report*EventHandlers: the audit row is added to the scoped
            // context and only persists when the processor saves after publishing.
            var repository = new AuditLogRepository(context);
            publisher.OnPublish = (eventId, _) =>
            {
                repository.Add(AuditLog.Create(
                    Guid.NewGuid(), "ReportResolved", "Report", eventId.ToString(), "{}",
                    DateTimeOffset.UtcNow).Value);
                return Task.CompletedTask;
            };
        }

        var processor = new OutboxProcessor(context, publisher, NullLogger<OutboxProcessor>.Instance);
        return new TestWorker(context, processor, publisher);
    }

    private async Task<int[]> RunConcurrentlyAsync(int workerCount, Func<int, Task<int>> work)
    {
        using var gate = new ManualResetEventSlim(false);

        var tasks = Enumerable.Range(0, workerCount)
            .Select(index => Task.Run(async () =>
            {
                gate.Wait();
                return await work(index);
            }))
            .ToArray();

        gate.Set();
        return await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(120));
    }

    private async Task ResetAsync()
    {
        await ExecuteRawAsync("DELETE FROM dbo.moderation_audit_logs;");
        await ExecuteRawAsync("DELETE FROM dbo.outbox_messages;");
    }

    private async Task<List<(Guid MessageId, Guid EventId)>> SeedAsync(int count)
    {
        var seeded = new List<(Guid, Guid)>();
        var now = DateTimeOffset.UtcNow;

        await using var connection = new SqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();

        for (var i = 0; i < count; i++)
        {
            var messageId = Guid.NewGuid();
            var eventId = Guid.NewGuid();
            var occurredOn = now.AddSeconds(i);
            var payload = JsonSerializer.Serialize(new TestOutboxEvent(eventId, occurredOn));

            await using var command = new SqlCommand(
                """
                INSERT INTO dbo.outbox_messages (Id, OccurredOn, Type, Payload, Attempts, NextRetryAt, ProcessedAt, Error, ClaimedBy, ClaimedUntil)
                VALUES (@Id, @OccurredOn, @Type, @Payload, 0, NULL, NULL, NULL, NULL, NULL);
                """,
                connection);
            command.Parameters.AddWithValue("@Id", messageId);
            command.Parameters.AddWithValue("@OccurredOn", occurredOn);
            command.Parameters.AddWithValue("@Type", typeof(TestOutboxEvent).AssemblyQualifiedName!);
            command.Parameters.AddWithValue("@Payload", payload);
            await command.ExecuteNonQueryAsync();

            seeded.Add((messageId, eventId));
        }

        return seeded;
    }

    private async Task<OutboxMessage> GetMessageAsync(Guid messageId)
    {
        await using var context = CreateContext();
        return await context.OutboxMessages
            .AsNoTracking()
            .SingleAsync(m => m.Id == messageId);
    }

    private async Task<List<OutboxMessage>> GetAllMessagesAsync()
    {
        await using var context = CreateContext();
        return await context.OutboxMessages.AsNoTracking().ToListAsync();
    }

    private async Task<int> AuditCountAsync()
    {
        await using var context = CreateContext();
        return await context.AuditLogs.CountAsync();
    }

    private async Task ExecuteRawAsync(string sql, params SqlParameter[] parameters)
    {
        await using var connection = new SqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class TestWorker(
        VoyaraDbContext context,
        OutboxProcessor processor,
        RecordingPublisher publisher) : IAsyncDisposable
    {
        public VoyaraDbContext Context { get; } = context;

        public OutboxProcessor Processor { get; } = processor;

        public RecordingPublisher Publisher { get; } = publisher;

        public ValueTask DisposeAsync() => Context.DisposeAsync();
    }
}
