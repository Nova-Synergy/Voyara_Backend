using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;
using Voyara.Infrastructure.Persistence;

namespace Voyara.Api.Health;

/// <summary>Verifies connectivity to the primary SQL Server database.</summary>
public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly VoyaraDbContext _dbContext;

    /// <summary>Creates the health check.</summary>
    public DatabaseHealthCheck(VoyaraDbContext dbContext) => _dbContext = dbContext;

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("Database connection is healthy.")
                : HealthCheckResult.Unhealthy("Database connection failed.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database check threw an exception.", ex);
        }
    }
}

/// <summary>Verifies connectivity to the Redis cache (degraded when unavailable because caching fails open).</summary>
public sealed class RedisHealthCheck : IHealthCheck
{
    private readonly IConnectionMultiplexer _multiplexer;

    /// <summary>Creates the health check.</summary>
    public RedisHealthCheck(IConnectionMultiplexer multiplexer) => _multiplexer = multiplexer;

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!_multiplexer.IsConnected)
            {
                return HealthCheckResult.Degraded("Redis multiplexer is not connected.");
            }

            await _multiplexer.GetDatabase().PingAsync();
            return HealthCheckResult.Healthy("Redis connection is healthy.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Degraded("Redis ping failed.", ex);
        }
    }
}
