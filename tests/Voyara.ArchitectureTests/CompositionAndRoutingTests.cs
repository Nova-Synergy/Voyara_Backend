using System.Reflection;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Swashbuckle.AspNetCore.Swagger;
using Voyara.Api.Controllers;
using Voyara.Api.DependencyInjection;
using Voyara.Api.Middleware;
using Voyara.Application.Abstractions;
using Voyara.Application.DependencyInjection;
using Voyara.Infrastructure.DependencyInjection;
using Voyara.Worker;
using Xunit;

namespace Voyara.ArchitectureTests;

public sealed class CompositionAndRoutingTests
{
    private static IConfiguration BuildTestConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:ConnectionString"] = "Server=localhost;Database=VoyaraTest;Trusted_Connection=True;TrustServerCertificate=True;",
            ["Redis:ConnectionString"] = "localhost:6379",
            ["Jwt:SigningKey"] = new string('k', 40),
            ["Jwt:Issuer"] = "Voyara",
            ["Jwt:Audience"] = "Voyara",
            ["Ai:Provider"] = "Stub"
        }).Build();

    [Fact]
    public void ServiceProvider_ValidatesOnBuild_AndResolvesAllMediatRHandlers()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(BaseApiController).Assembly.GetName().Name
        });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:ConnectionString"] = "Server=localhost;Database=VoyaraTest;Trusted_Connection=True;TrustServerCertificate=True;",
            ["Redis:ConnectionString"] = "localhost:6379",
            ["Jwt:SigningKey"] = new string('k', 40),
            ["Jwt:Issuer"] = "Voyara",
            ["Jwt:Audience"] = "Voyara",
            ["Ai:Provider"] = "Stub",
            ["Cors:AllowedOrigins:0"] = "https://localhost"
        });

        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddApiServices(builder.Configuration);
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateOnBuild = true;
            options.ValidateScopes = true;
        });

        using var app = builder.Build();
        using var scope = app.Services.CreateScope();

        var handlerInterfaces = typeof(ApplicationServiceExtensions).Assembly
            .GetTypes()
            .Where(t => !t.IsAbstract && !t.IsInterface)
            .SelectMany(t => t.GetInterfaces())
            .Where(i => i.IsGenericType && (
                i.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)
                || i.GetGenericTypeDefinition() == typeof(IRequestHandler<>)
                || i.GetGenericTypeDefinition() == typeof(INotificationHandler<>)))
            .Distinct()
            .ToList();

        Assert.NotEmpty(handlerInterfaces);

        foreach (var handlerInterface in handlerInterfaces)
        {
            var resolved = scope.ServiceProvider.GetServices(handlerInterface).ToList();
            Assert.True(resolved.Count > 0, $"Could not resolve handler for {handlerInterface}");
        }

        var swagger = scope.ServiceProvider.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
        Assert.NotEmpty(swagger.Paths);

        var categoryListResponse = swagger.Paths["/api/v1/admin/categories"]
            .Operations[Microsoft.OpenApi.Models.OperationType.Get]
            .Responses["200"]
            .Content["application/json"].Schema;
        Assert.Equal("array", categoryListResponse.Type);
        Assert.Equal("CategoryResponse", categoryListResponse.Items.Reference.Id);

        var categoryResponse = swagger.Paths["/api/v1/admin/categories/{id}"]
            .Operations[Microsoft.OpenApi.Models.OperationType.Get]
            .Responses["200"]
            .Content["application/json"].Schema;
        Assert.Equal("CategoryResponse", categoryResponse.Reference.Id);
    }

    [Fact]
    public void WorkerHost_RegistersBothOutboxWorkerAndGuideExpirationWorker()
    {
        var cfg = BuildTestConfiguration();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(cfg);
        services.AddHostedService<Voyara.Worker.Worker>();
        services.AddHostedService<GuideRequestExpirationWorker>();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        var hostedServices = provider.GetServices<IHostedService>().Select(s => s.GetType()).ToList();
        Assert.Contains(typeof(Voyara.Worker.Worker), hostedServices);
        Assert.Contains(typeof(GuideRequestExpirationWorker), hostedServices);
    }

    [Fact]
    public void ApiControllers_HaveUniqueVerbAndRouteTemplates()
    {
        var controllerTypes = typeof(BaseApiController).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(BaseApiController).IsAssignableFrom(t))
            .ToList();

        var guideControllers = controllerTypes
            .Where(t => t.GetCustomAttribute<RouteAttribute>()?.Template == "api/v1/guides")
            .ToList();
        Assert.Single(guideControllers);

        var endpoints = new HashSet<(string Verb, string Template)>();
        foreach (var controller in controllerTypes)
        {
            var controllerName = controller.Name.EndsWith("Controller", StringComparison.Ordinal)
                ? controller.Name[..^"Controller".Length]
                : controller.Name;
            var baseRoute = (controller.GetCustomAttribute<RouteAttribute>()?.Template ?? string.Empty)
                .Replace("[controller]", controllerName, StringComparison.OrdinalIgnoreCase)
                .Trim('/');

            foreach (var method in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                foreach (var httpAttr in method.GetCustomAttributes<HttpMethodAttribute>())
                {
                    var actionRoute = (httpAttr.Template ?? string.Empty).Trim('/');
                    var fullTemplate = string.IsNullOrEmpty(actionRoute)
                        ? baseRoute
                        : $"{baseRoute}/{actionRoute}";
                    fullTemplate = fullTemplate.ToLowerInvariant();

                    foreach (var verb in httpAttr.HttpMethods)
                    {
                        var added = endpoints.Add((verb.ToUpperInvariant(), fullTemplate));
                        Assert.True(added, $"Duplicate endpoint found: {verb} {fullTemplate} on {controller.FullName}.{method.Name}");
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData("concurrency", 409)]
    [InlineData("unique", 409)]
    public async Task ExceptionHandlingMiddleware_MapsPersistenceConflictsTo409(string kind, int expectedStatus)
    {
        Exception exception = kind == "concurrency"
            ? new ConcurrencyConflictException()
            : new UniqueConstraintViolationException("UX_Test");

        var middleware = new ExceptionHandlingMiddleware(
            _ => throw exception,
            NullLogger<ExceptionHandlingMiddleware>.Instance,
            new TestHostEnvironment());

        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().BuildServiceProvider()
        };
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedStatus, context.Response.StatusCode);
    }

    [Fact]
    public async Task ExceptionHandlingMiddleware_MapsClientCancelledRequestTo499()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var middleware = new ExceptionHandlingMiddleware(
            _ => throw new OperationCanceledException(cts.Token),
            NullLogger<ExceptionHandlingMiddleware>.Instance,
            new TestHostEnvironment());

        var context = new DefaultHttpContext
        {
            RequestAborted = cts.Token,
            RequestServices = new ServiceCollection().BuildServiceProvider()
        };
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(499, context.Response.StatusCode);
    }

    [Fact]
    public async Task RequestTrackingMiddleware_SanitizesControlCharactersInCorrelationId()
    {
        var middleware = new RequestTrackingMiddleware(
            _ => Task.CompletedTask,
            NullLogger<RequestTrackingMiddleware>.Instance);

        var context = new DefaultHttpContext();
        context.Request.Headers["X-Correlation-ID"] = "abc\r\n\t\0def-" + new string('x', 80);

        await middleware.InvokeAsync(context);

        Assert.DoesNotContain("\r", context.TraceIdentifier, StringComparison.Ordinal);
        Assert.DoesNotContain("\n", context.TraceIdentifier, StringComparison.Ordinal);
        Assert.DoesNotContain("\t", context.TraceIdentifier, StringComparison.Ordinal);
        Assert.DoesNotContain("\0", context.TraceIdentifier, StringComparison.Ordinal);
        Assert.Equal(64, context.TraceIdentifier.Length);
    }

    private sealed class TestHostEnvironment : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "Voyara.Api";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = ".";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
