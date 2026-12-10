# Complete Project Reference

This document consolidates the key components across all layers of `Voyara.sln` into a single cross-reference map.

## 1. Cross-Layer Component Matrix

| Module / Subdomain | Domain Entities | Application Layer | Infrastructure Persistence / Adapter | API / Worker Entry Point |
| :--- | :--- | :--- | :--- | :--- |
| **Identity** | `User`, `Role`, `RefreshToken`, `TouristProfile`, `Interest`, `VisitHistory` | `Identity/` (8 cmds, 4 queries) | `UserConfiguration`, `RoleConfiguration` (seeded), `TouristProfileConfiguration`, `JwtTokenService`*, `IdentityPasswordHasher`*, `CurrentUser`, `LocalFileStorage` | `AuthController`, `UsersController`, `TouristProfileController` |
| **Geography** | `Country`, `City` | `Geography/` (8 cmds), `DTOs/Queries/` (4 queries) | `CountryConfiguration`, `CityConfiguration`, `CountryRepository`*, `CityRepository`* | `CountriesController`, `CitiesController` |
| **Localization** | `Language`, `DestinationTranslation` | `Localization/` (3 cmds, 3 queries; 2 cmds in `Queries/`) | `LanguageConfiguration`, `DestinationTranslationConfiguration`, `LanguageRepository` | `LanguagesController`, `DestinationTranslationsController` |
| **Catalog** | `Category`, `Destination`, `DestinationImage`, `OpeningHour`, `OpeningException`, `TicketPrice` | `Catalog/` (8 cmds, 4 queries) | `CategoryConfiguration`, `DestinationConfiguration` (PostGIS + `xmin`), `DestinationRepository`, `CategoryRepository` | `DestinationsController`, `AdminDestinationsController`, `CategoriesController` |
| **Guides & Chat** | `GuideProfile`, `GuideLanguage`, `GuideExpertise`, `GuideAvailability`, `GuideTimeOff`, `GuidePricing`, `GuideRequest`, `GuideSession`, `GuideReview`, `ChatThread`, `ChatMessage` | `Guides/` (14 cmds, 13 queries) | 11 EF configs, `GuideProfileRepository`, `GuideReadRepository`, `GuideRequestRepository`* (`pg_advisory_xact_lock`), `GuideRequestReadRepository`*, `GuideRoleGranter`, 9 empty sub-repos | `GuidesController` (in `Guide/` & `Guides/`), `AdminGuidesController`, `GuideRequestsController`, `GuideSessionsController`, `GuideReviewsController`, `ChatThreadsController`, `ChatHub`, `GuideRequestExpirationWorker` |
| **Trips** | `Trip`, `TripShare` | `Trips/` (5 cmds, 3 queries) | `TripRepository`* (no EF config) | `TripsController` |
| **Planning & Cost** | `Journey`, `JourneyDay`, `JourneyItem`, `CostEstimate`, `CostLine`, `CostRule` (empty) | `Planning/` (6 cmds, 2 queries, `JourneyConstraintValidator`), `CostEstimation/` (1 cmd, 4 queries, 3 estimators) | `JourneyRepository`* (no EF config), `CachedExchangeRateProvider` -> `StubExchangeRateProvider` | `JourneysController` |
| **AI Assistant** | `Conversation`, `Message`, `AIUsageLog`, `ImageAnalysis`, `RecommendationLog` | `AiAssistant/` (5 cmds, 3 queries, `AiContextService`) | `ConversationRepository`* (no EF config), `UsageLoggingAiProvider` -> `RateLimitedAiProvider` -> `StubAiProvider` (`OllamaAiProvider` unwired) | `AssistantController` |
| **Transportation** | `CityTransport`, `TransportRoute`, `Station`, `DestinationTransport`, `TransportType` | `Transportation/` (3 cmds, 2 queries) | `CityTransportConfiguration` (PostGIS), `TransportTypeConfiguration` (seeded), `CityTransportRepository`, `CityTransportReadRepository`*, `TransportTypeRepository` | `TransportationsController` |
| **Community** | `Review`, `ReviewPhoto`, `Favorite`, `PlaceSuggestion`, `SuggestionPhoto` | `Community/` (8 cmds, 5 queries) | 5 EF configs, `ReviewRepository`, `FavoriteRepository`, `PlaceSuggestionRepository` | *(No API controller)* |
| **Moderation** | `Report`, `AuditLog` | `Moderation/` (5 cmds, 4 queries, 3 event handlers) | `ReportConfiguration`, `AuditLogConfiguration` (`jsonb`), `ReportRepository`, `AuditLogRepository` | *(No API controller)* |
| **Recommendations** | *(uses `RecommendationLog`)* | `Recommendations/` (1 cmd, 3 queries) | `RecommendationFeedbackRepository`*, `PopularityRecommendationStrategy` (stub) | `RecommendationsController` |
| **Culture & Rules** | `LocalRule`, `LocalRuleTranslation`, `RuleScope` | *(None)* | `LocalRuleConfiguration`, `LocalRuleRepository` | *(No API controller)* |
| **Local Info** | `AwarenessArticle`, `EmbassyContact`, `SafetyGuide` | *(Empty `.gitkeep`)* | *(Empty `.gitkeep`)* | *(No API controller)* |
| **Notifications** | `Notification`, `NotificationPreference`, `NotificationTemplate` | *(Empty `.gitkeep`)* | `InAppNotificationChannel` (stub), `EmailNotificationChannel` (stub) | *(No API controller)* |
| **Outbox & Cross-Cutting** | `AggregateRoot`, `IDomainEvent` | `DomainEventNotification<T>`, 5 MediatR behaviors | `AuditInterceptor`, `OutboxInterceptor`, `OutboxMessage`, `OutboxProcessor`, `RedisCacheService` | `ExceptionHandlingMiddleware`, `Worker.cs` (unregistered) |

*\* Marked items exist in `Voyara.Infrastructure` but are not currently registered in `InfrastructureServiceExtensions.AddInfrastructure`.*

---

## 2. Documentation Index (`docs/ai-context/`)

- [00-PROJECT-OVERVIEW.md](file:///c:/vs-communtiy2026/Voyara/Voyara_Backend/docs/ai-context/00-PROJECT-OVERVIEW.md) — Purpose, solution projects, capability status
- [01-PROJECT-STRUCTURE.md](file:///c:/vs-communtiy2026/Voyara/Voyara_Backend/docs/ai-context/01-PROJECT-STRUCTURE.md) — Repository tree and per-project file responsibilities
- [02-ARCHITECTURE.md](file:///c:/vs-communtiy2026/Voyara/Voyara_Backend/docs/ai-context/02-ARCHITECTURE.md) — Clean Architecture, DDD, CQRS pipeline, DI & Mermaid diagrams
- [03-TECHNOLOGIES-AND-DEPENDENCIES.md](file:///c:/vs-communtiy2026/Voyara/Voyara_Backend/docs/ai-context/03-TECHNOLOGIES-AND-DEPENDENCIES.md) — NuGet packages, frameworks, external services
- [04-DATABASE-DOCUMENTATION.md](file:///c:/vs-communtiy2026/Voyara/Voyara_Backend/docs/ai-context/04-DATABASE-DOCUMENTATION.md) — `VoyaraDbContext`, ERD, EF configurations, seeding, migrations status
- [05-API-DOCUMENTATION.md](file:///c:/vs-communtiy2026/Voyara/Voyara_Backend/docs/ai-context/05-API-DOCUMENTATION.md) — All controllers, routes, auth policies, SignalR `ChatHub`
- [06-DOMAIN-AND-BUSINESS-LOGIC.md](file:///c:/vs-communtiy2026/Voyara/Voyara_Backend/docs/ai-context/06-DOMAIN-AND-BUSINESS-LOGIC.md) — SharedKernel primitives, value objects, domain invariants
- [07-EXECUTION-FLOWS.md](file:///c:/vs-communtiy2026/Voyara/Voyara_Backend/docs/ai-context/07-EXECUTION-FLOWS.md) — Startup, HTTP pipeline, booking/chat, and worker sequence diagrams
- [08-TESTING-STRUCTURE.md](file:///c:/vs-communtiy2026/Voyara/Voyara_Backend/docs/ai-context/08-TESTING-STRUCTURE.md) — Test projects, frameworks, and existing test coverage
- [09-CONFIGURATION-AND-SETUP.md](file:///c:/vs-communtiy2026/Voyara/Voyara_Backend/docs/ai-context/09-CONFIGURATION-AND-SETUP.md) — Config sections, env vars, launch profiles, run instructions
- [10-FEATURES-DOCUMENTATION.md](file:///c:/vs-communtiy2026/Voyara/Voyara_Backend/docs/ai-context/10-FEATURES-DOCUMENTATION.md) — Feature-by-feature breakdown and implementation status
- [11-AI-QUICK-CONTEXT.md](file:///c:/vs-communtiy2026/Voyara/Voyara_Backend/docs/ai-context/11-AI-QUICK-CONTEXT.md) — Concise AI agent onboarding reference
