using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Voyara.Api.Authorization;
using Voyara.Api.Health;
using Voyara.Infrastructure.Identity;

namespace Voyara.Api.DependencyInjection;

/// <summary>Composition root for the API host concerns.</summary>
public static class ApiServiceExtensions
{
    /// <summary>Name of the default CORS policy.</summary>
    public const string DefaultCorsPolicy = "VoyaraCors";

    /// <summary>Registers controllers, JWT authentication, policies, Swagger, SignalR, health checks and tracing.</summary>
    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;

            foreach (var configuredProxy in configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [])
            {
                if (!System.Net.IPAddress.TryParse(configuredProxy, out var proxyAddress))
                {
                    throw new InvalidOperationException(
                        $"ReverseProxy:KnownProxies contains an invalid IP address: '{configuredProxy}'.");
                }

                options.KnownProxies.Add(proxyAddress);
            }
        });

        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

        // Fail fast: running without a strong signing key would make every login fail at runtime.
        if (System.Text.Encoding.UTF8.GetByteCount(jwt.SigningKey ?? string.Empty) < JwtOptions.MinSigningKeyLength)
        {
            throw new InvalidOperationException(
                $"Configuration '{JwtOptions.SectionName}:SigningKey' must be at least {JwtOptions.MinSigningKeyLength} bytes. " +
                "Supply it per environment (user-secrets or the Jwt__SigningKey environment variable).");
        }

        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                // Keep claim names exactly as issued ("sub", "email", "role") instead of remapping them.
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey!)),
                    ValidateIssuer = !string.IsNullOrWhiteSpace(jwt.Issuer),
                    ValidateAudience = !string.IsNullOrWhiteSpace(jwt.Audience),
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "sub",
                    RoleClaimType = JwtTokenService.RoleClaimType
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];

                        if (!string.IsNullOrEmpty(accessToken)
                            && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization(AuthorizationPolicies.Register);

        // CORS Configuration
        var allowedOrigins = configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? [];

        if (allowedOrigins.Length == 0)
        {
            throw new InvalidOperationException(
                "Cors:AllowedOrigins must contain at least one allowed frontend origin.");
        }

        services.AddCors(options =>
        {
            options.AddPolicy(DefaultCorsPolicy, policy =>
            {
                policy
                    .WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });

        services.AddSignalR();

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", failureStatus: HealthStatus.Unhealthy)
            .AddCheck<RedisHealthCheck>("redis", failureStatus: HealthStatus.Degraded);

        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Voyara API",
                Version = "v1"
            });

            // API contracts live in both Voyara.Api and Voyara.Application. Include each
            // generated XML file so Swagger can render summaries for controllers and DTOs.
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var xmlPath = Path.ChangeExtension(assembly.Location, ".xml");
                if (File.Exists(xmlPath))
                {
                    options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
                }
            }

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Enter a JWT issued for the Voyara API."
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

        services
            .AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("Voyara.Api"))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddOtlpExporter());

        return services;
    }
}
