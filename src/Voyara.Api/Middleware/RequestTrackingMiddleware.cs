using System.Diagnostics;
using System.Security.Claims;
using Microsoft.Extensions.Logging;
using Serilog.Context;

namespace Voyara.Api.Middleware;

/// <summary>
/// Tracks every incoming HTTP request with a correlation ID, execution timing,
/// client/user metadata, and structured Serilog enrichment.
/// </summary>
public sealed partial class RequestTrackingMiddleware
{
    private const string CorrelationHeader = "X-Correlation-ID";

    private readonly RequestDelegate _next;
    private readonly ILogger<RequestTrackingMiddleware> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="RequestTrackingMiddleware"/>.
    /// </summary>
    public RequestTrackingMiddleware(
        RequestDelegate next,
        ILogger<RequestTrackingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// Processes the HTTP request, enriches Serilog's <see cref="LogContext"/>,
    /// and logs request lifecycle details.
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context);
        context.TraceIdentifier = correlationId;

        context.Response.OnStarting(() =>
        {
            if (!context.Response.Headers.ContainsKey(CorrelationHeader))
            {
                context.Response.Headers[CorrelationHeader] = correlationId;
            }

            return Task.CompletedTask;
        });

        var method = context.Request.Method;
        var rawPath = context.Request.Path.Value ?? "/";
        var path = MaskSensitivePathSegments(rawPath);
        var queryString = MaskSensitiveQueryString(context.Request.Query);
        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent = context.Request.Headers.UserAgent.ToString();
        var traceId = Activity.Current?.TraceId.ToString() ?? correlationId;

        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("TraceId", traceId))
        using (LogContext.PushProperty("ClientIp", clientIp))
        using (LogContext.PushProperty("UserAgent", userAgent))
        using (LogContext.PushProperty("RequestMethod", method))
        using (LogContext.PushProperty("RequestPath", path))
        {
            LogRequestStarted(
                _logger,
                method,
                path,
                queryString,
                correlationId,
                clientIp);

            var startTimestamp = Stopwatch.GetTimestamp();
            Exception? unhandledException = null;

            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                unhandledException = ex;
                throw;
            }
            finally
            {
                var elapsedMs = Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;

                var statusCode = unhandledException is not null
                    ? StatusCodes.Status500InternalServerError
                    : context.Response.StatusCode;

                var userId = ResolveUserId(context);

                using (LogContext.PushProperty("UserId", userId))
                using (LogContext.PushProperty("StatusCode", statusCode))
                using (LogContext.PushProperty("ElapsedMs", elapsedMs))
                {
                    if (unhandledException is not null ||
                        statusCode >= StatusCodes.Status500InternalServerError)
                    {
                        LogRequestFailed(
                            _logger,
                            unhandledException,
                            method,
                            path,
                            queryString,
                            statusCode,
                            elapsedMs,
                            correlationId,
                            userId);
                    }
                    else if (statusCode >= StatusCodes.Status400BadRequest)
                    {
                        LogRequestWarning(
                            _logger,
                            method,
                            path,
                            queryString,
                            statusCode,
                            elapsedMs,
                            correlationId,
                            userId);
                    }
                    else
                    {
                        LogRequestCompleted(
                            _logger,
                            method,
                            path,
                            queryString,
                            statusCode,
                            elapsedMs,
                            correlationId,
                            userId);
                    }
                }
            }
        }
    }

    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "HTTP {Method} {Path}{QueryString} started | CorrelationId: {CorrelationId} | ClientIp: {ClientIp}")]
    private static partial void LogRequestStarted(
        ILogger logger,
        string method,
        string path,
        string queryString,
        string correlationId,
        string clientIp);

    [LoggerMessage(
        EventId = 1002,
        Level = LogLevel.Error,
        Message = "HTTP {Method} {Path}{QueryString} responded {StatusCode} in {ElapsedMs:0.00} ms | CorrelationId: {CorrelationId} | UserId: {UserId}")]
    private static partial void LogRequestFailed(
        ILogger logger,
        Exception? exception,
        string method,
        string path,
        string queryString,
        int statusCode,
        double elapsedMs,
        string correlationId,
        string userId);

    [LoggerMessage(
        EventId = 1003,
        Level = LogLevel.Warning,
        Message = "HTTP {Method} {Path}{QueryString} responded {StatusCode} in {ElapsedMs:0.00} ms | CorrelationId: {CorrelationId} | UserId: {UserId}")]
    private static partial void LogRequestWarning(
        ILogger logger,
        string method,
        string path,
        string queryString,
        int statusCode,
        double elapsedMs,
        string correlationId,
        string userId);

    [LoggerMessage(
        EventId = 1004,
        Level = LogLevel.Information,
        Message = "HTTP {Method} {Path}{QueryString} responded {StatusCode} in {ElapsedMs:0.00} ms | CorrelationId: {CorrelationId} | UserId: {UserId}")]
    private static partial void LogRequestCompleted(
        ILogger logger,
        string method,
        string path,
        string queryString,
        int statusCode,
        double elapsedMs,
        string correlationId,
        string userId);

    private static string ResolveCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(CorrelationHeader, out var headerValue)
            && !string.IsNullOrWhiteSpace(headerValue))
        {
            var sanitized = new string(
                headerValue.ToString()
                    .Where(c => !char.IsControl(c))
                    .ToArray())
                .Trim();

            if (sanitized.Length > 0)
            {
                return sanitized.Length <= 64 ? sanitized : sanitized[..64];
            }
        }

        return Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
    }

    private static string MaskSensitivePathSegments(string path)
    {
        const string sharedSegment = "/trips/shared/";

        var idx = path.IndexOf(sharedSegment, StringComparison.OrdinalIgnoreCase);

        if (idx < 0)
        {
            return path;
        }

        var prefixEnd = idx + sharedSegment.Length;

        return string.Concat(path.AsSpan(0, prefixEnd), "***");
    }

    private static string MaskSensitiveQueryString(IQueryCollection query)
    {
        if (query.Count == 0)
        {
            return string.Empty;
        }

        var parts = new List<string>(query.Count);

        foreach (var (key, values) in query)
        {
            var isSensitive =
                key.Equals("access_token", StringComparison.OrdinalIgnoreCase)
                || key.Equals("token", StringComparison.OrdinalIgnoreCase)
                || key.Equals("refreshToken", StringComparison.OrdinalIgnoreCase)
                || key.Equals("password", StringComparison.OrdinalIgnoreCase);

            var displayValue = isSensitive
                ? "[REDACTED]"
                : Uri.EscapeDataString(values.ToString());

            parts.Add($"{Uri.EscapeDataString(key)}={displayValue}");
        }

        return "?" + string.Join('&', parts);
    }

    private static string ResolveUserId(HttpContext context)
    {
        var user = context.User;

        if (user?.Identity?.IsAuthenticated != true)
        {
            return "anonymous";
        }

        return user.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? user.FindFirstValue("sub")
               ?? "authenticated";
    }
}