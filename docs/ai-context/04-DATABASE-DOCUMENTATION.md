# Database Documentation

## 1. Database Provider & `VoyaraDbContext`

- **File:** `src/Voyara.Infrastructure/Persistence/VoyaraDbContext.cs`
- **Configured Provider:** PostgreSQL with PostGIS spatial support (`options.UseNpgsql(databaseOptions.ConnectionString, npgsql => npgsql.UseNetTopologySuite())` in `InfrastructureServiceExtensions.cs`).
  - Entity configurations use PostgreSQL-specific column types and concurrency tokens (`xmin`, `geometry(Point,4326)`, `jsonb`, `"\"IsDeleted\" = false"`).
  - `GuideRequestRepository.AcquireGuideLockAsync` uses PostgreSQL transaction-scoped advisory locks (`pg_advisory_xact_lock`).
- **Interceptors Registered on `VoyaraDbContext`:**
  1. `AuditInterceptor`: Sets `CreatedAt`/`CreatedBy` on `Added`, `UpdatedAt`/`UpdatedBy` on `Modified`, and converts `Deleted` on `AuditableEntity` into soft-delete (`IsDeleted = true`).
  2. `OutboxInterceptor`: Converts `AggregateRoot.DomainEvents` into `OutboxMessage` rows before saving and clears events on the aggregates.
- **`OnModelCreating`:** Calls `modelBuilder.ApplyConfigurationsFromAssembly(typeof(VoyaraDbContext).Assembly)`.

### `DbSet<T>` Properties on `VoyaraDbContext` (20 sets)
- **Identity:** `Users`, `Roles`, `Interests`, `TouristProfiles`
- **Localization & Geography:** `Languages`, `Countries`, `Cities`
- **Catalog:** `Destinations`, `Categories`
- **Community:** `Reviews`, `ReviewPhotos`, `Favorites`, `PlaceSuggestions`, `SuggestionPhotos`
- **Transportation:** `TransportTypes`, `CityTransports`
- **Culture & Rules:** `LocalRules`
- **Moderation:** `Reports`, `AuditLogs`
- **Outbox:** `OutboxMessages`

*(Note: `Guides` entities do not have explicit `DbSet<T>` properties on `VoyaraDbContext`, but are mapped via `IEntityTypeConfiguration<T>` classes and accessed via `_context.Set<T>()`. `Trip`, `Journey`, `Conversation`, `CostEstimate`, `LocalInfo`, and `Notifications` entities have no EF Core configuration classes in `Persistence/Configurations/`.)*

---

## 2. Entity Relationship Diagram (Configured Schema)

```mermaid
erDiagram
    User ||--o| TouristProfile : "1:1"
    User ||--o{ RefreshToken : "has"
    User }o--o{ Role : "user_roles"
    User ||--o| GuideProfile : "1:1"
    User ||--o{ GuideRequest : "requests"

    TouristProfile }o--o{ Interest : "tourist_profile_interests"
    TouristProfile ||--o{ VisitHistory : "visits"
    Destination ||--o{ VisitHistory : "visited in"

    Country ||--o{ City : "contains"
    City ||--o{ Destination : "hosts"
    City ||--o{ GuideProfile : "serves"
    Category ||--o{ Destination : "categorizes"

    Destination ||--o{ DestinationImage : "images"
    Destination ||--o{ OpeningHour : "hours"
    Destination ||--o{ OpeningException : "exceptions"
    Destination ||--o{ TicketPrice : "prices"
    Destination ||--o{ DestinationTranslation : "translations"
    Language ||--o{ DestinationTranslation : "language"

    Review ||--o{ ReviewPhoto : "photos"
    PlaceSuggestion ||--o{ SuggestionPhoto : "photos"

    GuideProfile ||--o{ GuideLanguage : "speaks"
    GuideProfile ||--o{ GuideExpertise : "expertise"
    Category ||--o{ GuideExpertise : "category"
    GuideProfile ||--o{ GuideAvailability : "schedule"
    GuideProfile ||--o{ GuideTimeOff : "time off"
    GuideProfile ||--o{ GuidePricing : "pricing"
    GuideProfile ||--o{ GuideReview : "reviews"
    GuideProfile ||--o{ GuideRequest : "receives"

    GuideRequest ||--o| GuideSession : "1:1"
    GuideRequest ||--o| GuideReview : "1:1"
    GuideRequest ||--o{ ChatThread : "threads"
    ChatThread ||--o{ ChatMessage : "messages"

    TransportType ||--o{ CityTransport : "type"
    CityTransport ||--o{ TransportRoute : "owns routes"
    TransportRoute ||--o{ Station : "owns stations"
    CityTransport ||--o{ DestinationTransport : "links"
    Destination ||--o{ DestinationTransport : "linked"

    LocalRule ||--o{ LocalRuleTranslation : "owns translations"
```

---

## 3. Configured Tables, Keys, and Special Mappings

### Identity
- **`User`**: PK `Id` (`Guid`, `ValueGeneratedNever`). Unique index on `Email` (254). Soft-delete query filter (`!IsDeleted`). M:N `Roles` via `user_roles`. 1:N `RefreshTokens` (Cascade).
- **`Role`**: PK `Id` (`int`). Unique index on `Name` (50). Seeded with `Tourist` (1), `TourGuide` (2), `Admin` (3).
- **`RefreshToken`**: PK `Id` (`Guid`, `ValueGeneratedNever`). Index `UserId`, unique index `TokenHash` (256).
- **`TouristProfile`**: PK `Id` (`Guid`, `ValueGeneratedNever`). 1:1 `User` (unique `UserId`, Cascade). `Budget` enum stored as string (20). M:N `Interests` via `tourist_profile_interests`.
- **`Interest`**: PK `Id` (`int`). Unique index on `Code` (50).
- **`VisitHistory`**: PK `Id` (`Guid`, `ValueGeneratedNever`). FK `DestinationId` (Restrict). Index `(TouristProfileId, VisitedOn)`.

### Geography & Localization
- **`Country`**: PK `Id` (`int`). Property `IsCode` mapped to column `IsoCode` (`char(2)`), unique index with filter `"\"IsDeleted\" = false"`. Soft-delete filter.
- **`City`**: PK `Id` (`Guid`). FK `CountryId` (Restrict). Index `(CountryId, IsActive)`. Soft-delete filter.
- **`Language`**: PK `Code` (`string`, 10). `Name` (100).
- **`DestinationTranslation`**: Composite PK `(DestinationId, LanguageCode)`. FK `LanguageCode` (Restrict).

### Catalog
- **`Category`**: PK `Id` (`Guid`, `ValueGeneratedNever`). Unique index `Code` (50).
- **`Destination`**: PK `Id` (`Guid`, `ValueGeneratedNever`). `Location` mapped to PostGIS `geometry(Point,4326)` with GIST index. `xmin` (`uint`) concurrency token (`IsRowVersion()`). `Status` enum as string (20). Soft-delete filter. Cascade to `Images`, `OpeningHours`, `OpeningExceptions`, `TicketPrices`, `Translations`.
- **`DestinationImage`**, **`OpeningHour`** (unique `(DestinationId, Day)`), **`OpeningException`** (unique `(DestinationId, Date)`), **`TicketPrice`** (owns `Money Price`, unique `(DestinationId, VisitorType)`).

### Community
- **`Review`** (`community_reviews`), **`ReviewPhoto`** (`community_review_photos`), **`Favorite`** (`community_favorites`, unique `(UserId, DestinationId)`), **`PlaceSuggestion`** (`community_place_suggestions`, `Location` as `geometry(Point,4326)`), **`SuggestionPhoto`** (`community_suggestion_photos`). All except `ReviewPhoto` have `!IsDeleted` query filters.

### Guides
- **`GuideProfile`**: PK `Id` (`Guid`). 1:1 `User` (Restrict), `City` (Restrict). Cascade to `Languages`, `Expertise`, `Availability`, `TimeOff`, `Pricing`. Restrict to `Reviews`, `GuideRequests`.
- **`GuideRequest`**: PK `Id` (`Guid`). Unique index `(GuideProfileId, Date, StartTime)`. Indexes `(GuideProfileId, Status)`, `(UserId, Status)`, `(Status, ExpiresAt)`. 1:1 `GuideSession` (Restrict), 1:1 `GuideReview` (Restrict), 1:N `ChatThreads` (Cascade).
- **`GuideSession`** (unique `GuideRequestId`), **`GuideReview`**, **`GuideLanguage`** (unique `(GuideProfileId, LanguageCode)`), **`GuideExpertise`**, **`GuideAvailability`**, **`GuideTimeOff`** (unique `(GuideProfileId, Date)`), **`GuidePricing`**, **`ChatThread`**, **`ChatMessage`**.

### Transportation, Culture/Rules, Moderation & Outbox
- **`TransportType`** (`transport_types`): Seeded with 6 types (`METRO`, `BUS`, `MICROBUS`, `TAXI`, `RIDE_HAILING`, `TRAM`).
- **`CityTransport`** (`city_transports`): Unique `(CityId, TransportTypeId)` filtered by `"\"IsDeleted\" = false"`. Owns `TransportRoute` (`transport_routes`) -> `Station` (`stations`, `geometry(Point,4326)`), and `DestinationTransport` (`destination_transports`).
- **`LocalRule`** (`local_rules`): Owns `RuleScope` and `LocalRuleTranslation` (`local_rule_translations`). Soft-delete filter.
- **`Report`** (`moderation_reports`): Owns `ReportTarget`. Soft-delete filter.
- **`AuditLog`** (`moderation_audit_logs`): PK `long Id` (`ValueGeneratedOnAdd`). `Details` mapped to `details_json` (`jsonb`).
- **`OutboxMessage`** (`outbox_messages`): PK `Guid Id`. Indexes `ProcessedAt`, `NextRetryAt`.

---

## 4. Migrations, Seeding & Repositories

- **Migrations:** **None.** No `Migrations/` folder or EF Core migration files exist in the repository.
- **Seeding:** Model-level `HasData` only in `RoleConfiguration` (3 roles) and `TransportTypeConfiguration` (6 transport types). No runtime `DbInitializer` class exists.
- **Repositories:**
  - **26 implemented EF Core repositories** in `src/Voyara.Infrastructure/Persistence/Repositories/`.
  - **9 empty placeholder guide repositories** in `src/Voyara.Infrastructure/Persistence/Repositories/Guides/` (`ChatMessageRepository`, `ChatThreadRepository`, `GuideAvailabilityRepository`, `GuideExpertiseRepository`, `GuideLanguageRepository`, `GuidePricingRepository`, `GuideReviewRepository`, `GuideSessionRepository`, `GuideTimeOffRepository`).
  - **DI Registration Note:** `InfrastructureServiceExtensions.cs` registers 15 repositories; 11 implemented repositories (`CountryRepository`, `CityRepository`, `GuideRequestRepository`, `GuideRequestReadRepository`, `CityTransportReadRepository`, `ConversationRepository`, `RecommendationFeedbackRepository`, `TripRepository`, `JourneyRepository`, `UserRepository`, `RoleRepository`) are not currently registered in `InfrastructureServiceExtensions.cs`.
