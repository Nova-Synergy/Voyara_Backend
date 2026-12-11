
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Voyara.Application.Abstractions;

namespace Voyara.Api.Middleware;

/// <summary>
/// Global exception handler converting unhandled exceptions into ProblemDetails responses.
/// Internal details are hidden outside the development environment.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    private static readonly Action<ILogger, string, string, Exception?>
        RequestCancelledLogger = LoggerMessage.Define<string, string>(
            LogLevel.Information,
            new EventId(1, nameof(RequestCancelledLogger)),
            "Request cancelled by client while processing {Method} {Path}");

    private static readonly Action<ILogger, string, string, Exception?>
        ConcurrencyConflictLogger = LoggerMessage.Define<string, string>(
            LogLevel.Warning,
            new EventId(2, nameof(ConcurrencyConflictLogger)),
            "Concurrency conflict while processing {Method} {Path}");

    private static readonly Action<ILogger, string, string, Exception?>
        UniqueConstraintConflictLogger = LoggerMessage.Define<string, string>(
            LogLevel.Warning,
            new EventId(3, nameof(UniqueConstraintConflictLogger)),
            "Unique constraint conflict while processing {Method} {Path}");

    private static readonly Action<ILogger, string, string, Exception?>
        UnhandledExceptionLogger = LoggerMessage.Define<string, string>(
            LogLevel.Error,
            new EventId(4, nameof(UnhandledExceptionLogger)),
            "Unhandled exception while processing {Method} {Path}");

    /// <summary>
    /// Creates the middleware.
    /// </summary>
    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    /// <summary>
    /// Invokes the middleware.
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException)
            when (context.RequestAborted.IsCancellationRequested)
        {
            RequestCancelledLogger(
                _logger,
                context.Request.Method,
                context.Request.Path.Value ?? string.Empty,
                null);

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 499;
            }
        }
        catch (Exception exception)
            when (exception is ConcurrencyConflictException
                or DbUpdateConcurrencyException)
        {
            // Another request changed the same row first.
            ConcurrencyConflictLogger(
                _logger,
                context.Request.Method,
                context.Request.Path.Value ?? string.Empty,
                exception);

            await WriteConflictAsync(
                context,
                "The resource was modified by another request. Reload it and try again.",
                "General.ConcurrencyConflict");
        }
        catch (UniqueConstraintViolationException exception)
        {
            UniqueConstraintConflictLogger(
                _logger,
                context.Request.Method,
                context.Request.Path.Value ?? string.Empty,
                exception);

            await WriteConflictAsync(
                context,
                "A record with the same unique value already exists.",
                "General.UniqueConstraintViolation");
        }
        catch (Exception exception)
        {
            UnhandledExceptionLogger(
                _logger,
                context.Request.Method,
                context.Request.Path.Value ?? string.Empty,
                exception);

            await WriteProblemAsync(context, exception);
        }
    }

    private static async Task WriteConflictAsync(
        HttpContext context,
        string detail,
        string errorCode)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.StatusCode = StatusCodes.Status409Conflict;

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Conflict",
            Detail = detail,
            Instance = context.Request.Path
        };

        problemDetails.Extensions["errorCode"] = errorCode;

        await context.Response.WriteAsJsonAsync(
            problemDetails,
            (JsonSerializerOptions?)null,
            "application/problem+json",
            CancellationToken.None);
    }

    private async Task WriteProblemAsync(
        HttpContext context,
        Exception exception)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred.",
            Detail = _environment.IsDevelopment()
                ? exception.ToString()
                : "An unexpected error occurred. Please try again later.",
            Instance = context.Request.Path
        };

        await context.Response.WriteAsJsonAsync(
            problemDetails,
            (JsonSerializerOptions?)null,
            "application/problem+json",
            CancellationToken.None);
    }
}
