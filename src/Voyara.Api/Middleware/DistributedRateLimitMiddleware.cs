using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.RateLimiting;
using Voyara.Application.Abstractions.RateLimiting;

namespace Voyara.Api.Middleware;

/// <summary>Enforces endpoint quotas using the shared rate-limit store.</summary>
public sealed class DistributedRateLimitMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<DistributedRateLimitMiddleware> _logger;

    /// <summary>Creates the middleware.</summary>
    public DistributedRateLimitMiddleware(
        RequestDelegate next,
        ILogger<DistributedRateLimitMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>Checks the endpoint quota before dispatching the request.</summary>
    public async Task InvokeAsync(HttpContext context, IRateLimitStore rateLimitStore)
    {
        var policy = context.GetEndpoint()?.Metadata.GetMetadata<DistributedRateLimitAttribute>();
        if (policy is null)
        {
            await _next(context);
            return;
        }

        var partition = policy.PartitionByUser
            ? context.User.FindFirstValue("sub")
            : context.Connection.RemoteIpAddress?.ToString();
        partition = string.IsNullOrWhiteSpace(partition) ? "unknown" : partition;

        try
        {
            var decision = await rateLimitStore.ConsumeAsync(
                $"{policy.Policy}:{partition}",
                policy.PermitLimit,
                TimeSpan.FromSeconds(policy.WindowSeconds),
                context.RequestAborted);

            if (!decision.IsAllowed)
            {
                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(decision.RetryAfter.TotalSeconds))
                    .ToString(CultureInfo.InvariantCulture);
                await context.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Too many requests",
                    Detail = "Please wait before trying again."
                }, context.RequestAborted);
                return;
            }
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Distributed request limiter is unavailable for policy {Policy}.", policy.Policy);
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Request service temporarily unavailable",
                Detail = "Please try again later."
            }, context.RequestAborted);
            return;
        }

        await _next(context);
    }
}
