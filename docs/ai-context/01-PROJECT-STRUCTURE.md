# Project Structure

## 1. Repository Root

```text
Voyara_Backend/
├── .gitignore
├── Directory.Build.props                # Shared MSBuild props (Nullable, ImplicitUsings, XML docs)
├── Travel_Bridge_UML_Design_Document.docx # Design document (legacy/reference name: Travel Bridge)
├── Voyara.sln                           # Visual Studio solution (6 src projects, 2 test projects)
├── docs/
│   ├── domain-audit.md                  # Historical domain layer audit report
│   └── ai-context/                      # Generated AI & developer documentation
├── src/
│   ├── Voyara.SharedKernel/             # Core DDD & Result primitives
│   ├── Voyara.Domain/                   # Domain model & repository contracts
│   ├── Voyara.Application/              # CQRS handlers, validators, behaviors, DTOs
│   ├── Voyara.Infrastructure/           # EF Core, Redis, Identity, external adapters
│   ├── Voyara.Api/                      # ASP.NET Core Web API & SignalR host
│   └── Voyara.Worker/                   # Background worker host
└── tests/
    ├── Voyara.Application.UnitTests/    # xUnit handler & domain identity tests
    └── Voyara.ArchitectureTests/        # NetArchTest project (no test classes yet)
```

---

## 2. Project-by-Project Breakdown

### `src/Voyara.SharedKernel/`
Foundational building blocks with zero external dependencies.
- `Entities/`: `BaseEntity.cs`, `AuditableEntity.cs`, `AggregateRoot.cs`
- `Events/`: `IDomainEvent.cs`
- `Guards/`: `Guard.cs`
- `Results/`: `Error.cs`, `ErrorType.cs`, `Result.cs`, `ResultT.cs`
- `ValueObjects/`: `ValueObject.cs`

### `src/Voyara.Domain/`
Pure domain model depending only on `Voyara.SharedKernel`.
- `Entities/`: 14 domain subdomains:
  - `AiAssistant/` (`AIUsageLog`, `Conversation`, `ImageAnalysis`, `Message`, `RecommendationLog`)
  - `Catalog/` (`Category`, `Destination`, `DestinationImage`, `OpeningException`, `OpeningHour`, `TicketPrice`)
  - `Community/` (`Favorite`, `FavoriteErrors`, `PlaceSuggestion`, `PlaceSuggestionErrors`, `Review`, `ReviewErrors`, `ReviewPhoto`, `SuggestionPhoto`)
  - `CostEstimation/` (`CostEstimate`, `CostEstimateErrors`, `CostRule` [empty placeholder])
  - `CultureandRules/` (`LocalRule`, `LocalRuleErrors`, `LocalRuleTranslation`, `RuleScope`)
  - `Geography/` (`City`, `Country`)
  - `Guides/` (`ChatMessage`, `ChatThread`, `GuideAvailability`, `GuideExpertise`, `GuideLanguage`, `GuidePricing`, `GuideProfile`, `GuideRequest`, `GuideReview`, `GuideSession`, `GuideTimeOff`)
  - `Identity/` (`Interest`, `RefreshToken`, `Role`, `TouristProfile`, `User`, `VisitHistory`)
  - `LocalInfo/` (`AwarenessArticle`, `EmbassyContact`, `SafetyGuide`)
  - `Localization/` (`DestinationTranslation`, `Language`)
  - `Moderation/` (`AuditLog`, `AuditLogErrors`, `Report`, `ReportErrors`)
  - `Notifications/` (`Notification`, `NotificationErrors`, `NotificationPreference`, `NotificationTemplate`, `NotificationTemplateErrors`)
  - `Transportation/` (`CityTransport`, `CityTransportErrors`, `DestinationTransport`, `Station`, `StationInput`, `TransportRoute`, `TransportType`, `TransportTypeErrors`)
  - `TripAndJourney/` (`Journey`, `JourneyDay`, `JourneyItem`, `Trip`, `TripShare`)
- `Enums/`: 24 domain enums
- `Events/`: Domain events for `Catalog/`, `Community/`, and `Moderation/`
- `Repositories/`: 18 subdomain folders (some active interfaces, some empty interfaces, some `.gitkeep`-only folders)
- `ValueObjects/`: `AuditDetails`, `CostLine` (note: inherits `AuditableEntity`), `CostRange`, `GeoPoint`, `LanguageCode`, `Money`, `NotificationMessage`, `NotificationPayload`, `PhotoUrl`, `Rating`, `ReportTarget`, `TripRequirements`, `ValidationResult`

### `src/Voyara.Application/`
Application use-cases and cross-cutting MediatR pipeline.
- `DependencyInjection/ApplicationServiceExtensions.cs`: Registers MediatR, 5 pipeline behaviors, FluentValidation, Mapster, and scoped application services.
- `Abstractions/`: Core interfaces (`IAiProvider`, `ICacheService`, `IConversationRepository`, `ICurrentUser`, `IDateTime`, `IExchangeRateProvider`, `IFileStorage`, `INotificationChannel`, `IOutboxProcessor`, `IRecommendationFeedbackRepository`, `IRecommendationStrategy`, `IUnitOfWork`), `Authorization/` (`AuthorizeRequestAttribute`, `Roles`), `Events/` (`DomainEventNotification<T>`), `Identity/` (`IPasswordHasher`, `ITokenService`), `Messaging/` (`IBaseCommand`, `ICommand`, `IQuery`, `ICachedQuery`).
- `Behaviors/`: `LoggingBehavior`, `AuthorizationBehavior`, `ValidationBehavior`, `CachingBehavior`, `TransactionBehavior`, `PipelineResultFactory`.
- Feature folders: `AiAssistant/`, `Catalog/`, `Community/`, `CostEstimation/`, `Geography/`, `Guides/`, `Identity/`, `Localization/`, `Moderation/`, `Planning/`, `Recommendations/`, `Transportation/`, `Trips/`.
- Empty placeholder folders (`.gitkeep` only): `Administration/`, `Currency/`, `LocalInfo/`, `Notifications/`, `Search/`.
- `DTOs/`: Shared response DTOs and Geography query handlers (`DTOs/Queries/`).
- `Mappings/`: `CatalogMappingConfig.cs` (`IRegister`), `TouristProfileMappings.cs`.

### `src/Voyara.Infrastructure/`
Persistence, external integrations, and technical adapters.
- `DependencyInjection/InfrastructureServiceExtensions.cs`: Registers options, `VoyaraDbContext`, interceptors, repositories, Redis, Identity helpers, AI/currency/storage/notification adapters, and Outbox processor.
- `Persistence/`:
  - `VoyaraDbContext.cs` & `UnitOfWork.cs`
  - `Configurations/`: 38 `IEntityTypeConfiguration<T>` classes + 5 owned-type helper configs
  - `Interceptors/`: `AuditInterceptor.cs`, `OutboxInterceptor.cs`
  - `Outbox/`: `OutboxMessage.cs`, `OutboxProcessor.cs`
  - `Repositories/`: 26 active EF Core repository implementations + 9 empty guide sub-repositories
- `Ai/`: `AiOptions.cs`, `OllamaAiProvider.cs`, `RateLimitedAiProvider.cs`, `StubAiProvider.cs`, `UsageLoggingAiProvider.cs`
- `Caching/`: `RedisOptions.cs`, `RedisCacheService.cs`
- `Currency/`: `CachedExchangeRateProvider.cs`, `StubExchangeRateProvider.cs`
- `FileStorage/`: `FileStorageOptions.cs`, `LocalFileStorage.cs`
- `Identity/`: `CurrentUser.cs`, `GuideRoleGranter.cs`, `IdentityPasswordHasher.cs`, `JwtOptions.cs`, `JwtTokenService.cs`
- `Notifications/`: `EmailNotificationChannel.cs`, `InAppNotificationChannel.cs`
- `Recommendations/`: `PopularityRecommendationStrategy.cs`

### `src/Voyara.Api/`
HTTP API and SignalR entry point.
- `Program.cs`: Host startup, Serilog, DI composition, middleware pipeline, SignalR hub, health check.
- `DependencyInjection/ApiServiceExtensions.cs`: Controllers, JWT Bearer auth, Authorization policies, SignalR, HealthChecks, Swagger, OpenTelemetry.
- `Authorization/AuthorizationPolicies.cs`: `Authenticated`, `AdminOnly`, `TouristOnly`, `GuideOnly`.
- `Middleware/ExceptionHandlingMiddleware.cs`: Maps `DbUpdateConcurrencyException` (409) and unhandled exceptions (500) to `ProblemDetails`.
- `Hubs/ChatHub.cs`: SignalR hub at `/hubs/chat`.
- `Controllers/`: 22 controller files (including `BaseApiController` and duplicate `GuidesController` under `Guide/` and `Guides/`).
- `Contracts/`: Request record models organized by module (`Catalog`, `Guide`, `Guides`, `Identity`, `Planning`, `Transportation`).
- `appsettings.json`, `appsettings.Development.json`, `Properties/launchSettings.json`.
- `WeatherForecast.cs`: Unused template class.

### `src/Voyara.Worker/`
Background worker host.
- `Program.cs`: Generic Host setup registering Application, Infrastructure, and `GuideRequestExpirationWorker`.
- `GuideRequestExpirationWorker.cs`: Periodic background service (every 1 minute) expiring overdue guide requests.
- `Worker.cs`: Background service polling `IOutboxProcessor` every 5 seconds (currently **not registered** in `Program.cs`).
- `appsettings.json`, `appsettings.Development.json`, `Properties/launchSettings.json`.

### `tests/`
- `Voyara.Application.UnitTests/`: `Catalog/DestinationsHandlersTests.cs`, `Domain/CityAndCountryIdentityTests.cs`, `Geography/CitiesHandlersTests.cs`, `Geography/CountriesHandlersTests.cs`.
- `Voyara.ArchitectureTests/`: `Voyara.ArchitectureTests.csproj` (no `.cs` files).
