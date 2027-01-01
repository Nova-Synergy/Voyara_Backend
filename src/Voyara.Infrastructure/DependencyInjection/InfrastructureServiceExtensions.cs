using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using Voyara.Application.Abstractions.Identity;
using Voyara.Application.Abstractions;
using Voyara.Application.Administration.Users;
using Voyara.Application.CultureRules;
using Voyara.Application.Currency;
using Voyara.Application.Guides;
using Voyara.Application.Moderation;
using Voyara.Application.Transportation;
using Voyara.Domain.Repositories.Administration;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.Community;
using Voyara.Domain.Repositories.Culture_Rules;
using Voyara.Domain.Repositories.Geography;
using Voyara.Domain.Repositories.Guides;
using Voyara.Domain.Repositories.Identity;
using Voyara.Domain.Repositories.LocalInfo;
using Voyara.Domain.Repositories.Localization;
using Voyara.Domain.Repositories.Moderation;
using Voyara.Domain.Repositories.Notifications;
using Voyara.Domain.Repositories.Transportation;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.Infrastructure.Persistence.Repositories.Geography;
using Voyara.Infrastructure.Persistence.Repositories.Notifications;
using Voyara.Infrastructure.Persistence.Repository.Guides;
using Voyara.Infrastructure.Persistence.Repositories.LocalInfo;
using Voyara.Infrastructure.Ai;
using Voyara.Infrastructure.Caching;
using Voyara.Infrastructure.Currency;
using Voyara.Infrastructure.FileStorage;
using Voyara.Infrastructure.Identity;
using Voyara.Infrastructure.Notifications;
using Voyara.Infrastructure.Places;
using Voyara.Infrastructure.Recommendations;
using Voyara.Infrastructure.RateLimiting;
using Voyara.Application.Abstractions.RateLimiting;

using Voyara.Infrastructure.Persistence;
using Voyara.Infrastructure.Persistence.Interceptors;
using Voyara.Infrastructure.Persistence.Outbox;
using Voyara.Infrastructure.Persistence.Repositories.Administration;
using Voyara.Infrastructure.Persistence.Repositories.Catalog;
using Voyara.Infrastructure.Persistence.Repositories.Community;
using Voyara.Infrastructure.Persistence.Repositories.Culture_Rules;
using Voyara.Infrastructure.Persistence.Repositories.Guides;
using Voyara.Infrastructure.Persistence.Repositories.Identity;
using Voyara.Infrastructure.Persistence.Repositories.Localization;
using Voyara.Infrastructure.Persistence.Repositories.Moderation;
using Voyara.Infrastructure.Persistence.Repositories.Transportation;
using Voyara.Infrastructure.Persistence.Repositories.TripAndJourney;
using Voyara.Infrastructure.Seeding;

namespace Voyara.Infrastructure.DependencyInjection;

/// <summary>
/// Composition root for the Infrastructure layer.
/// </summary>
public static class InfrastructureServiceExtensions
{
    /// <summary>
    /// Registers persistence, caching, adapters, decorators and outbox services.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationPreferenceRepository, NotificationPreferenceRepository>();
        services.AddScoped<ILanguageRepository, LanguageRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddOptions<DatabaseOptions>().Bind(configuration.GetSection(DatabaseOptions.SectionName));
        services.AddOptions<RedisOptions>().Bind(configuration.GetSection(RedisOptions.SectionName));
        services.AddOptions<FileStorageOptions>().Bind(configuration.GetSection(FileStorageOptions.SectionName));
        services.AddOptions<AiOptions>().Bind(configuration.GetSection(AiOptions.SectionName));
        services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.SectionName));

        // Forgot / reset password: SMTP settings, reset-link settings, signed token service and the mailer.
        services.AddOptions<EmailOptions>().Bind(configuration.GetSection(EmailOptions.SectionName));
        services.AddOptions<PasswordResetOptions>()
            .Bind(configuration.GetSection(PasswordResetOptions.SectionName))
            .PostConfigure(options =>
            {
                // No explicit frontend address: fall back to the first allowed CORS origin (the frontend itself).
                if (string.IsNullOrWhiteSpace(options.FrontendBaseUrl))
                {
                    options.FrontendBaseUrl = configuration["Cors:AllowedOrigins:0"] ?? string.Empty;
                }
            });
        services.AddSingleton<IPasswordResetTokenService, PasswordResetTokenService>();
        services.AddSingleton<IPasswordResetMailer, SmtpPasswordResetMailer>();

        services.AddScoped<SaveChangesInterceptor, AuditInterceptor>();
        services.AddScoped<SaveChangesInterceptor, OutboxInterceptor>();
        services.AddScoped<SaveChangesInterceptor, CatalogCacheInvalidationInterceptor>();

        services.AddDbContext<VoyaraDbContext>((sp, options) =>
        {
            var databaseOptions = sp
                .GetRequiredService<
                    Microsoft.Extensions.Options.IOptions<DatabaseOptions>>()
                .Value;

            options.UseSqlServer(
                    databaseOptions.ConnectionString,
                    sql => sql.UseNetTopologySuite())
                .AddInterceptors(
                    sp.GetServices<SaveChangesInterceptor>().ToArray());
        });

        services.AddSingleton<IJsonSeedDataLoader, JsonSeedDataLoader>();
        services.AddScoped<IDatabaseSeedModule, LocalizationSeedModule>();
        services.AddScoped<IDatabaseSeedModule, GeographySeedModule>();
        services.AddScoped<IDatabaseSeedModule, CatalogSeedModule>();
        services.AddScoped<IDatabaseSeedModule, InterestsSeedModule>();
        services.AddScoped<IDatabaseSeedModule, DevelopmentAccountsSeedModule>();
        services.AddScoped<IDatabaseSeeder, DatabaseSeeder>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Catalog & Geography repositories
        services.AddScoped<IDestinationRepository, DestinationRepository>();
        services.AddScoped<IDestinationMapReader, DestinationMapReader>();
        services.AddScoped<IPlaceSuggestionRepository, PlaceSuggestionRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ICityRepository, CityRepository>();
        services.AddScoped<ICountryRepository, CountryRepository>();

        // Identity repositories & security services
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<ITouristProfileRepository, TouristProfileRepository>();
        services.AddScoped<IInterestRepository, InterestRepository>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        // Community & Moderation repositories
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IFavoriteRepository, FavoriteRepository>();
        services.AddScoped<IPlaceSuggestionRepository, PlaceSuggestionRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        // Administration & Transportation read repositories
        services.AddScoped<IDashboardStatisticsRepository, DashboardStatisticsRepository>();
        services.AddScoped<ICityTransportReadRepository, CityTransportReadRepository>();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddSingleton<IDateTime, SystemDateTime>();

        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var redisOptions = sp
                .GetRequiredService<
                    Microsoft.Extensions.Options.IOptions<RedisOptions>>()
                .Value;

            var config = ConfigurationOptions.Parse(redisOptions.ConnectionString);
            config.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(config);
        });

        services.AddSingleton<ICacheService>(sp =>
            new RedisCacheService(
                sp.GetRequiredService<IConnectionMultiplexer>(),
                sp.GetRequiredService<ILogger<RedisCacheService>>()));

        // Local testing without Redis: set "RateLimiting": { "Provider": "InMemory" } (Development only).
        if (string.Equals(configuration["RateLimiting:Provider"], "InMemory", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IRateLimitStore, InMemoryRateLimitStore>();
        }
        else
        {
            services.AddSingleton<IRateLimitStore, RedisRateLimitStore>();
        }

        services.AddSingleton<IFileStorage, LocalFileStorage>();

        services.AddHttpClient(nameof(OllamaAiProvider));

        services.AddSingleton<IAiProvider>(sp =>
        {
            var aiOptions = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AiOptions>>();
            var optionsValue = aiOptions.Value;

            IAiProvider inner =
                string.Equals(optionsValue.Provider, "Stub", StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(optionsValue.OllamaBaseUrl)
                    ? new StubAiProvider()
                    : new OllamaAiProvider(
                        sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(OllamaAiProvider)),
                        aiOptions,
                        sp.GetRequiredService<ILogger<OllamaAiProvider>>());

            return new UsageLoggingAiProvider(
                new RateLimitedAiProvider(inner, optionsValue),
                sp.GetRequiredService<ILogger<UsageLoggingAiProvider>>());
        });

        AddCurrency(services, configuration);
        AddPlaces(services, configuration);

        services.AddScoped<INotificationChannel, InAppNotificationChannel>();
        services.AddScoped<INotificationChannel, EmailNotificationChannel>();

        services.AddSingleton<
            IRecommendationStrategy,
            PopularityRecommendationStrategy>();

        services.AddScoped<IOutboxProcessor, OutboxProcessor>();
        services.AddScoped<ILocalRuleRepository, LocalRuleRepository>();
        services.AddScoped<IRuleScopeLookup, RuleScopeLookup>();
        services.AddScoped<ILocalRuleReader, LocalRuleReader>();
        services.AddScoped<ISafetyGuideRepository, SafetyGuideRepository>();
        services.AddScoped<IEmbassyContactRepository, EmbassyContactRepository>();
        services.AddScoped<IAwarenessArticleRepository, AwarenessArticleRepository>();

        services.AddScoped<Voyara.Application.SafetyEmergency.ISafetyGuideRepository, Voyara.Infrastructure.Persistence.Repositories.SafetyEmergency.SafetyGuideRepository>();
        services.AddScoped<Voyara.Application.SafetyEmergency.IEmbassyContactRepository, Voyara.Infrastructure.Persistence.Repositories.SafetyEmergency.EmbassyContactRepository>();
        services.AddScoped<Voyara.Application.SafetyEmergency.IEmergencyContactRepository, Voyara.Infrastructure.Persistence.Repositories.SafetyEmergency.EmergencyContactRepository>();
        services.AddScoped<Voyara.Application.SafetyEmergency.ISafetyScopeLookup, Voyara.Infrastructure.Persistence.Repositories.SafetyEmergency.SafetyScopeLookup>();

        services.AddScoped<ICityTransportRepository, CityTransportRepository>();
        services.AddScoped<ITransportTypeRepository, TransportTypeRepository>();
        services.AddScoped<IJourneyRepository, JourneyRepository>();
        services.AddScoped<ITripRepository, TripRepository>();
        services.AddScoped<IRecommendationFeedbackRepository, Persistence.Repositories.Recommendations.RecommendationFeedbackRepository>();
        services.AddScoped<IConversationRepository, Persistence.Repositories.AiAssistant.ConversationRepository>();
        services.AddScoped<IAdminAiMonitoringRepository, Persistence.Repositories.AiAssistant.AdminAiMonitoringRepository>();

        services.AddScoped<IGuideProfileRepository, GuideProfileRepository>();
        services.AddScoped<IGuideReadRepository, GuideReadRepository>();
        services.AddScoped<IGuideRoleGranter, GuideRoleGranter>();
        services.AddScoped<IGuideRequestRepository, GuideRequestRepository>();
        services.AddScoped<IGuideRequestReadRepository, GuideRequestReadRepository>();
        services.AddScoped<IGuideAvailabilityRepository, GuideAvailabilityRepository>();
        services.AddScoped<IGuideExpertiseRepository, GuideExpertiseRepository>();
        services.AddScoped<IGuideLanguageRepository, GuideLanguageRepository>();
        services.AddScoped<IGuidePricingRepository, GuidePricingRepository>();
        services.AddScoped<IGuideReviewRepository, GuideReviewRepository>();
        services.AddScoped<IGuideSessionRepository, GuideSessionRepository>();
        services.AddScoped<IGuideTimeOffRepository, GuideTimeOffRepository>();
        services.AddScoped<IChatThreadRepository, ChatThreadRepository>();
        services.AddScoped<IChatMessageRepository, ChatMessageRepository>();


        // Identity and security
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IInterestRepository, InterestRepository>();
        services.AddScoped<ITouristProfileRepository, TouristProfileRepository>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        // Geography
        services.AddScoped<ICountryRepository, CountryRepository>();

        // Community
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IAdminReviewReadRepository, AdminReviewReadRepository>();
        services.AddScoped<IFavoriteRepository, FavoriteRepository>();
        services.AddScoped<IPlaceSuggestionRepository, PlaceSuggestionRepository>();

        // Administration
        services.AddScoped<IDashboardStatisticsRepository, DashboardStatisticsRepository>();

        // Transportation read model
        services.AddScoped<ICityTransportReadRepository, CityTransportReadRepository>();

        // Guides
        services.AddScoped<IGuideRequestRepository, GuideRequestRepository>();
        services.AddScoped<IGuideRequestReadRepository, GuideRequestReadRepository>();
        services.AddScoped<IGuideAvailabilityRepository, GuideAvailabilityRepository>();
        services.AddScoped<IGuideExpertiseRepository, GuideExpertiseRepository>();
        services.AddScoped<IGuideLanguageRepository, GuideLanguageRepository>();
        services.AddScoped<IGuidePricingRepository, GuidePricingRepository>();
        services.AddScoped<IGuideReviewRepository, GuideReviewRepository>();
        services.AddScoped<IGuideSessionRepository, GuideSessionRepository>();
        services.AddScoped<IGuideTimeOffRepository, GuideTimeOffRepository>();
        services.AddScoped<IChatThreadRepository, ChatThreadRepository>();
        services.AddScoped<IChatMessageRepository, ChatMessageRepository>();

        // Reporting and moderation (F29)
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IReportReadRepository, ReportReadRepository>();
        services.AddScoped<IAuditLogReadRepository, AuditLogReadRepository>();
        services.AddScoped<IReportTargetGateway, ReportTargetGateway>();

        services.AddScoped<IAdminUserReadRepository, AdminUserReadRepository>();
        services.AddScoped<IAdminUserStore, AdminUserStore>();

        return services;
    }

    private static void AddPlaces(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OverpassOptions>().Bind(configuration.GetSection(OverpassOptions.SectionName));
        services.AddMemoryCache();
        services.AddHttpClient(OverpassPlacesProvider.ClientName, (sp, client) =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<OverpassOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, options.TimeoutSeconds));
            client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
        });
        services.AddScoped<IPlacesProvider, OverpassPlacesProvider>();
    }

    private static void AddCurrency(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CurrencyOptions>().Bind(configuration.GetSection(CurrencyOptions.SectionName));
        services.AddSingleton<ICurrencyCatalog, ConfiguredCurrencyCatalog>();

        services.AddHttpClient(HttpExchangeRateProvider.ClientName, (sp, client) =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<CurrencyOptions>>().Value;
            client.BaseAddress = new Uri(options.ProviderBaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, options.TimeoutSeconds));
        });

        // One cache instance serves both the rate lookups and the cache management.
        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<CurrencyOptions>>().Value;
            IExchangeRateProvider source =
                string.Equals(options.Provider, CurrencyOptions.StubProvider, StringComparison.OrdinalIgnoreCase)
                    ? new StubExchangeRateProvider()
                    : new HttpExchangeRateProvider(
                        sp.GetRequiredService<IHttpClientFactory>(),
                        sp.GetRequiredService<ILogger<HttpExchangeRateProvider>>());

            return new CachedExchangeRateProvider(
                source,
                sp.GetRequiredService<ILogger<CachedExchangeRateProvider>>(),
                sp.GetRequiredService<IDateTime>(),
                TimeSpan.FromMinutes(Math.Max(1, options.FreshMinutes)),
                TimeSpan.FromHours(Math.Max(0, options.MaxStaleHours)));
        });
        services.AddSingleton<IExchangeRateProvider>(sp => sp.GetRequiredService<CachedExchangeRateProvider>());
        services.AddSingleton<IExchangeRateCache>(sp => sp.GetRequiredService<CachedExchangeRateProvider>());
    }
}
