# Features Documentation

## 1. Feature Interaction Diagram

```mermaid
flowchart TD
    Identity["Identity & Tourist Profile"] --> Trips["Trips & Sharing"]
    Identity --> Guides["Guides & Booking"]
    Identity --> Ai["AI Travel Assistant"]
    Geography["Geography & Localization"] --> Catalog["Catalog (Destinations & Categories)"]
    Geography --> Guides
    Geography --> Transport["Transportation"]
    Catalog --> Planning["Journey Planning & Cost Estimation"]
    Catalog --> Community["Community (Reviews, Favorites, Suggestions)"]
    Catalog --> Recommendations["Recommendations"]
    Trips --> Planning
    Ai --> Planning
    Guides --> Chat["Real-Time Chat (SignalR)"]
    Community --> Moderation["Moderation & Audit"]
    Moderation --> Outbox["Outbox & Event Handlers"]
```

---

## 2. Feature Breakdown & Implementation Status

### 1. Identity & Tourist Profile — **Implemented**
- **Purpose:** User registration, JWT + refresh token authentication, role assignment (`Tourist`, `TourGuide`, `Admin`), tourist profile/preferences, interests, and profile photo management.
- **API:** `AuthController`, `UsersController`, `TouristProfileController`
- **Application:** `Identity/Commands/` (`RegisterUser`, `Login`, `RefreshAccessToken`, `Logout`, `UpdateMyTouristProfile`, `UpdateMyPreferences`, `UploadMyProfileImage`, `RemoveMyProfileImage`), `Identity/Queries/` (`GetCurrentUser`, `GetMyTouristProfile`, `GetAvailableInterests`, `GetMyProfileImage`)
- **Domain:** `User`, `Role`, `RefreshToken`, `TouristProfile`, `Interest`, `VisitHistory`
- **Infrastructure:** `JwtTokenService`, `IdentityPasswordHasher`, `CurrentUser`, `LocalFileStorage` (stub for object storage), `UserRepository`, `RoleRepository`, `TouristProfileRepository`, `InterestRepository` *(note: `UserRepository`, `RoleRepository`, `JwtTokenService`, and `IdentityPasswordHasher` are not registered in `InfrastructureServiceExtensions.cs`)*.

### 2. Geography & Localization — **Implemented**
- **Purpose:** Admin management of countries, cities, supported languages, and destination translations.
- **API:** `CountriesController`, `CitiesController`, `LanguagesController`, `DestinationTranslationsController`
- **Application:** `Geography/Commands/` & `DTOs/Queries/`; `Localization/Commands/` & `Localization/Queries/`
- **Domain:** `Country`, `City`, `Language`, `DestinationTranslation`
- **Infrastructure:** `CountryRepository`, `CityRepository`, `LanguageRepository` *(note: `CountryRepository` and `CityRepository` are not registered in `InfrastructureServiceExtensions.cs`)*.

### 3. Catalog (Destinations & Categories) — **Implemented**
- **Purpose:** Manage destination categories and destinations (geo-coordinates, images, opening hours/exceptions, ticket prices, Draft/Published/Archived lifecycle) and search destinations.
- **API:** `DestinationsController`, `AdminDestinationsController`, `CategoriesController`
- **Application:** `Catalog/Commands/` (`CreateDestination`, `UpdateDestination`, `PublishDestination`, `ArchiveDestination`, `CreateCategory`, `UpdateCategory`, `ActivateCategory`, `DeactivateCategory`), `Catalog/Queries/` (`SearchDestinations`, `GetDestinationById`, `GetAllCategories`, `GetCategoryById`)
- **Domain:** `Destination`, `Category`, `DestinationImage`, `OpeningHour`, `OpeningException`, `TicketPrice`, `DestinationPublishedDomainEvent`
- **Infrastructure:** `DestinationRepository`, `CategoryRepository` (with PostGIS `geometry(Point,4326)` and `xmin` concurrency).

### 4. Trips & Sharing — **Implemented (API + App + Domain; EF Config Missing)**
- **Purpose:** Create/update/delete trips, attach journeys, and generate/revoke shareable tokens.
- **API:** `TripsController`
- **Application:** `Trips/Commands/` (`CreateTrip`, `UpdateTrip`, `DeleteTrip`, `ShareTrip`, `RevokeTripShare`), `Trips/Queries/` (`GetMyTrips`, `GetTripById`, `GetSharedTripByToken`)
- **Domain:** `Trip`, `TripShare`
- **Infrastructure:** `TripRepository` exists, but has no `DbSet` or `IEntityTypeConfiguration` in `VoyaraDbContext` and is not registered in `InfrastructureServiceExtensions.cs`.

### 5. Journey Planning & Cost Estimation — **Implemented (API + App + Domain; EF Config Missing)**
- **Purpose:** Generate itineraries, add/move/remove items, customize journeys, validate constraints, and estimate/convert transportation, accommodation, and activity costs.
- **API:** `JourneysController`
- **Application:** `Planning/Commands/`, `Planning/Queries/`, `JourneyConstraintValidator`, `CostEstimation/Commands/`, `CostEstimation/Queries/`, `TransportationCostEstimator`, `AccommodationCostEstimator`, `ActivitiesCostEstimator`
- **Domain:** `Journey`, `JourneyDay`, `JourneyItem`, `CostEstimate`, `CostLine` (`CostRule` is an empty placeholder)
- **Infrastructure:** `JourneyRepository` exists (no `DbSet`/EF config/DI registration); `CachedExchangeRateProvider` wraps `StubExchangeRateProvider` (4 hardcoded currency pairs).

### 6. Tour Guides, Booking Requests, Sessions & Chat — **Implemented**
- **Purpose:** Guide onboarding & admin approval/rejection/suspension, public guide search, booking requests with per-guide PostgreSQL advisory locking (`pg_advisory_xact_lock`), session creation, reviews, and real-time SignalR + REST chat.
- **API:** `GuidesController` (duplicated in `Guide/` and `Guides/`), `AdminGuidesController`, `GuideRequestsController`, `GuideSessionsController`, `GuideReviewsController`, `ChatThreadsController`, `ChatHub`
- **Worker:** `GuideRequestExpirationWorker` (expires overdue pending requests every 1 minute)
- **Application:** `Guides/Commands/` & `Guides/Queries/`
- **Domain:** `GuideProfile`, `GuideLanguage`, `GuideExpertise`, `GuideAvailability`, `GuideTimeOff`, `GuidePricing`, `GuideRequest`, `GuideSession`, `GuideReview`, `ChatThread`, `ChatMessage`
- **Infrastructure:** `GuideProfileRepository`, `GuideReadRepository`, `GuideRequestRepository`, `GuideRequestReadRepository`, `GuideRoleGranter`, plus 9 empty guide sub-repositories.

### 7. Transportation — **Implemented**
- **Purpose:** Manage transport types and city transport options, routes, stations, and destination links.
- **API:** `TransportationsController`
- **Application:** `Transportation/Commands/` & `Transportation/Queries/`
- **Domain:** `CityTransport`, `TransportRoute`, `Station`, `DestinationTransport`, `TransportType`
- **Infrastructure:** `CityTransportRepository`, `CityTransportReadRepository`, `TransportTypeRepository`

### 8. AI Travel Assistant — **Implemented (Stub AI Provider)**
- **Purpose:** Multi-turn travel assistant conversations, requirement extraction, destination context assembly, and AI recommendations.
- **API:** `AssistantController`
- **Application:** `AiAssistant/Commands/`, `AiAssistant/Queries/`, `AiContextService`
- **Domain:** `Conversation`, `Message`, `AIUsageLog`, `ImageAnalysis`, `RecommendationLog`
- **Infrastructure:** `ConversationRepository` (not registered in DI, no EF config); `UsageLoggingAiProvider` -> `RateLimitedAiProvider` -> `StubAiProvider` (`OllamaAiProvider` exists but is not registered).

### 9. Community & Moderation — **Partially Implemented (No API Controllers)**
- **Community:** Application commands/queries (`Review`, `Favorite`, `PlaceSuggestion`), Domain aggregates & events, EF Core configs, and repositories are implemented; no API controllers expose them yet.
- **Moderation:** Application commands/queries (`Report`, `AuditLog`), Domain aggregates & events, 3 `Outbox` MediatR event handlers (`ReportInvestigationStartedEventHandler`, `ReportActionTakenEventHandler`, `ReportResolvedEventHandler`), EF Core configs, and repositories are implemented; no API controllers expose them yet.

### 10. Recommendations, Culture & Rules, Local Info, Notifications — **Partially Implemented / Placeholder**
- **Recommendations:** `RecommendationsController` and Application queries/feedback command exist; `PopularityRecommendationStrategy` returns an empty list.
- **Culture & Rules:** `LocalRule` entity, EF config, and `LocalRuleRepository` exist; no Application handlers or API controller.
- **Local Info:** Domain entities (`AwarenessArticle`, `EmbassyContact`, `SafetyGuide`) exist; Application, Infrastructure, and API layers are empty.
- **Notifications:** Domain entities/enums exist; `InAppNotificationChannel` and `EmailNotificationChannel` are logger stubs; no Application handlers or API controller.
- **Administration / Search:** Empty `.gitkeep` folders only.
