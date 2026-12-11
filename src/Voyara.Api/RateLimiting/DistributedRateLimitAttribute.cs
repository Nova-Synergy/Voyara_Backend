namespace Voyara.Api.RateLimiting;

/// <summary>Marks an endpoint for a Redis-backed request quota.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class DistributedRateLimitAttribute : Attribute
{
    /// <summary>Creates a rate-limit policy.</summary>
    public DistributedRateLimitAttribute(string policy, int permitLimit, int windowSeconds, bool partitionByUser = false)
    {
        Policy = policy;
        PermitLimit = permitLimit;
        WindowSeconds = windowSeconds;
        PartitionByUser = partitionByUser;
    }

    /// <summary>Stable policy name included in the shared bucket key.</summary>
    public string Policy { get; }

    /// <summary>Requests allowed in one window.</summary>
    public int PermitLimit { get; }

    /// <summary>Window size in seconds.</summary>
    public int WindowSeconds { get; }

    /// <summary>Whether the bucket is keyed by the authenticated subject instead of the client IP.</summary>
    public bool PartitionByUser { get; }
}
