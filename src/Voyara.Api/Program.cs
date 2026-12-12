using Serilog;
using Voyara.Api.DependencyInjection;
using Voyara.Api.Hubs;
using Voyara.Api.Middleware;
using Voyara.Application.DependencyInjection;
using Voyara.Infrastructure.DependencyInjection;
using Voyara.Infrastructure.Configuration;
using Voyara.Infrastructure.Persistence;
using Voyara.Infrastructure.Seeding;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

ProductionConfigurationValidator.Validate(builder.Configuration, builder.Environment);

builder.Host.UseSerilog((context, loggerConfiguration) => loggerConfiguration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiServices(builder.Configuration);

var app = builder.Build();

var databaseOptions = app.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
if (!string.IsNullOrWhiteSpace(databaseOptions.ConnectionString))
{
    var connectionBuilder = new SqlConnectionStringBuilder(databaseOptions.ConnectionString);
    app.Logger.LogInformation(
        "Database configuration: Server={Server}, Database={Database}, Encrypt={Encrypt}, TrustServerCertificate={TrustServerCertificate}",
        connectionBuilder.DataSource,
        connectionBuilder.InitialCatalog,
        connectionBuilder.Encrypt,
        connectionBuilder.TrustServerCertificate);
}

if (app.Environment.IsDevelopment())
{
    await using var startupScope = app.Services.CreateAsyncScope();
    try
    {
        var dbContext = startupScope.ServiceProvider.GetRequiredService<VoyaraDbContext>();
        app.Logger.LogInformation("Applying pending database migrations in Development.");
        await dbContext.Database.MigrateAsync();
        app.Logger.LogInformation("Database migrations completed in Development.");

        var databaseSeeder = startupScope.ServiceProvider.GetRequiredService<IDatabaseSeeder>();
        await databaseSeeder.SeedAsync();
    }
    catch (Exception exception)
    {
        app.Logger.LogCritical(exception,
            "Development database migration or seeding failed; application startup is stopping.");
        throw;
    }
}

app.UseForwardedHeaders();
app.UseRouting();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.Use(async (context, next) =>
{
    context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
    context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
    context.Response.Headers.TryAdd("Referrer-Policy", "no-referrer");
    await next();
});

app.UseMiddleware<RequestTrackingMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
// In Development the Vite dev server proxies /api to the plain http address. Redirecting that call to https would
// send the browser to another origin without CORS headers and every request, login included, would fail.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseCors(ApiServiceExtensions.DefaultCorsPolicy);
app.UseAuthentication();
app.UseMiddleware<DistributedRateLimitMiddleware>();
app.UseAuthorization();
app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");
app.MapHealthChecks("/health");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


await app.RunAsync();
