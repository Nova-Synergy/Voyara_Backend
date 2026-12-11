using FluentValidation;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.DependencyInjection;
using Voyara.Application.AiAssistant.Services;
using Voyara.Application.Behaviors;
using Voyara.Application.CostEstimation.Services;
using Voyara.Application.Currency.Services;
using Voyara.Application.OfflineInformation.Services;
using Voyara.Application.Planning.Services;

namespace Voyara.Application.DependencyInjection;

/// <summary>Composition root for the Application layer.</summary>
public static class ApplicationServiceExtensions
{
    /// <summary>
    /// Registers MediatR with the pipeline behaviors, FluentValidation validators and Mapster
    /// mapping configurations from this assembly.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(typeof(ApplicationServiceExtensions).Assembly);
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(AuthorizationBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
            configuration.AddOpenBehavior(typeof(CachingBehavior<,>));
            configuration.AddOpenBehavior(typeof(TransactionBehavior<,>));
        });

        services.AddValidatorsFromAssembly(typeof(ApplicationServiceExtensions).Assembly);

        var typeAdapterConfig = TypeAdapterConfig.GlobalSettings;
        typeAdapterConfig.Scan(typeof(ApplicationServiceExtensions).Assembly);
        services.AddSingleton(typeAdapterConfig);
        services.AddMapster();

        services.AddScoped<IJourneyConstraintValidator, JourneyConstraintValidator>();
        services.AddScoped<IJourneyAccessAuthorizer, JourneyAccessAuthorizer>();
        services.AddScoped<ITransportationCostEstimator, TransportationCostEstimator>();
        services.AddScoped<IAccommodationCostEstimator, AccommodationCostEstimator>();
        services.AddScoped<IActivitiesCostEstimator, ActivitiesCostEstimator>();
        services.AddScoped<IAiContextService, AiContextService>();
        services.AddScoped<ICurrencyConverter, CurrencyConverter>();
        services.AddScoped<IOfflineContentService, OfflineContentService>();

        return services;
    }
}
