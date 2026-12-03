using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Identity;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.Identity;
using Voyara.Infrastructure.Persistence.Repositories.Identity;
using Voyara.Domain.Repositories.Transportation;
using Voyara.Domain.Repositories.Culture_Rules;
using Voyara.Infrastructure.Ai;
using Voyara.Infrastructure.Caching;
using Voyara.Infrastructure.Currency;
using Voyara.Infrastructure.FileStorage;
using Voyara.Infrastructure.Identity;
using Voyara.Infrastructure.Notifications;
using Voyara.Infrastructure.Persistence;
using Voyara.Infrastructure.Persistence.Interceptors;
using Voyara.Infrastructure.Persistence.Outbox;
using Voyara.Infrastructure.Persistence.Repositories.Catalog;
using Voyara.Infrastructure.Persistence.Repositories.Geography;
using Voyara.Infrastructure.Persistence.Repositories.Transportation;
using Voyara.Infrastructure.Persistence.Repositories.Culture_Rules;
using Voyara.Infrastructure.Recommendations;
using Voyara.Domain.Repositories.Transportation;
using Voyara.Infrastructure.Persistence.Repositories.Transportation;
using Voyara.Domain.Repositories.Localization;
using Voyara.Infrastructure.Persistence.Repositories.Localization;

using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.Infrastructure.Persistence.Repositories.TripAndJourney;

namespace Voyara.Infrastructure.DependencyInjection;

/// <summary>Composition root for the Infrastructure layer.</summary>
public static class InfrastructureServiceExtensions
{
    /// <summary>Registers persistence, caching, adapters, decorators and outbox services.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ILanguageRepository, LanguageRepository>();
        services.AddOptions<DatabaseOptions>().Bind(configuration.GetSection(DatabaseOptions.SectionName));
        services.AddOptions<RedisOptions>().Bind(configuration.GetSection(RedisOptions.SectionName));
        services.AddOptions<FileStorageOptions>().Bind(configuration.GetSection(FileStorageOptions.SectionName));
        services.AddOptions<AiOptions>().Bind(configuration.GetSection(AiOptions.SectionName));
        services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.SectionName));

        services.AddScoped<SaveChangesInterceptor, AuditInterceptor>();
        services.AddScoped<SaveChangesInterceptor, OutboxInterceptor>();

        services.AddDbContext<VoyaraDbContext>((sp, options) =>
        {
            var databaseOptions = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<DatabaseOptions>>().Value;
            options.UseSqlServer(databaseOptions.ConnectionString, sql => sql.UseNetTopologySuite())
                .AddInterceptors(sp.GetServices<SaveChangesInterceptor>().ToArray());
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IDestinationRepository, DestinationRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ICountryRepository, CountryRepository>();
        services.AddScoped<ICityRepository, CityRepository>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddSingleton<IDateTime, SystemDateTime>();

        services.AddSingleton(sp =>
        {
            var redisOptions = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<RedisOptions>>().Value;
            return new Lazy<IConnectionMultiplexer>(
                () => ConnectionMultiplexer.Connect(redisOptions.ConnectionString),
                LazyThreadSafetyMode.ExecutionAndPublication);
        });
        services.AddScoped<ICacheService>(sp => new RedisCacheService(
            sp.GetRequiredService<Lazy<IConnectionMultiplexer>>().Value));

        services.AddSingleton<IFileStorage, LocalFileStorage>();

        services.AddHttpClient<OllamaAiProvider>();

        services.AddSingleton<IAiProvider>(sp => new UsageLoggingAiProvider(
            new RateLimitedAiProvider(
                sp.GetRequiredService<OllamaAiProvider>(),
                sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AiOptions>>().Value),
            sp.GetRequiredService<ILogger<UsageLoggingAiProvider>>()));

        services.AddSingleton<IExchangeRateProvider>(sp => new CachedExchangeRateProvider(
            new StubExchangeRateProvider(),
            sp.GetRequiredService<ILogger<CachedExchangeRateProvider>>()));

        services.AddScoped<INotificationChannel, InAppNotificationChannel>();
        services.AddScoped<INotificationChannel, EmailNotificationChannel>();

        services.AddSingleton<IRecommendationStrategy, PopularityRecommendationStrategy>();

        services.AddScoped<IOutboxProcessor, OutboxProcessor>();
        services.AddScoped<ILocalRuleRepository, LocalRuleRepository>();

        services.AddScoped<ICityTransportRepository, CityTransportRepository>();
        services.AddScoped<ITransportTypeRepository, TransportTypeRepository>();
        services.AddScoped<IJourneyRepository, JourneyRepository>();
        services.AddScoped<ITripRepository, TripRepository>();
        services.AddScoped<IRecommendationFeedbackRepository, Persistence.Repositories.Recommendations.RecommendationFeedbackRepository>();
        services.AddScoped<IConversationRepository, Persistence.Repositories.AiAssistant.ConversationRepository>();

        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        return services;
    }
}
