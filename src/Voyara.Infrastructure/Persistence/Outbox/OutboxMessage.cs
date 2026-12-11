namespace Voyara.Infrastructure.Persistence.Outbox;

/// <summary>A serialized domain event persisted in the same transaction as its aggregate.</summary>
public sealed class OutboxMessage
{
    /// <summary>Identifier of the outbox message.</summary>
    public Guid Id { get; set; }

    /// <summary>UTC moment the domain event occurred.</summary>
    public DateTimeOffset OccurredOn { get; set; }

    /// <summary>Assembly-qualified type name of the domain event.</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>JSON-serialized domain event payload.</summary>
    public string Payload { get; set; } = string.Empty;

    /// <summary>Delivery attempts so far; incremented atomically when a worker claims the message.</summary>
    public int Attempts { get; set; }

    /// <summary>Earliest moment a failed message is retried; null when no retry is scheduled.</summary>
    public DateTimeOffset? NextRetryAt { get; set; }

    /// <summary>UTC moment the event was successfully published; null while pending.</summary>
    public DateTimeOffset? ProcessedAt { get; set; }

    /// <summary>Last publication error, if any.</summary>
    public string? Error { get; set; }

    /// <summary>
    /// Identifier of the worker that currently owns this message under a lease claim;
    /// null when the message is not claimed. Completion and failure updates are guarded
    /// by this value so a worker whose lease expired (and was reclaimed by another
    /// worker) cannot overwrite the new owner's state.
    /// </summary>
    public Guid? ClaimedBy { get; set; }

    /// <summary>
    /// UTC moment until which the current claim is valid. Once this moment passes the
    /// message becomes claimable again, which is how claims abandoned by crashed
    /// workers are recovered.
    /// </summary>
    public DateTimeOffset? ClaimedUntil { get; set; }
}
