# Voyara Backend – Comprehensive Code Quality, Architecture & Security Analysis

**Audit Date:** December 9, 2026  
**Scope:** Read-only static & build analysis of `Voyara.sln` (`src/*`, `tests/*`)  
**Methodology:** Direct source inspection across all layers (`SharedKernel`, `Domain`, `Application`, `Infrastructure`, `Api`, `Worker`, `tests`) and `dotnet build Voyara.sln --no-restore -v q` verification.

---

## 1. Executive Summary

The **Voyara Backend** is a .NET 8 modular monolith structured around **Clean Architecture**, **Domain-Driven Design (DDD)**, and **CQRS (MediatR)** with a **Transactional Outbox** pattern. While several vertical slices (such as `Guides`, `Community`, `Catalog`, and `Moderation`) demonstrate strong domain modeling, encapsulation, and MediatR pipeline discipline, the repository currently has **critical build, runtime, security, and persistence blockers** that prevent it from compiling, starting up, or operating safely in production.

### Key Highlights
- **Solution Does Not Compile:** `dotnet build Voyara.sln --no-restore` fails in `Voyara.Application` due to mismatched command/handler interfaces (`CreateLanguageCommand` vs `CreateLanguageCommandHandler`), orphaned handler references (`GetGuideDocumentQueryHandler`), and `CityId` type mismatches (`int` vs `Guid` in `CreateDestinationCommand`).
- **Database Provider Split-Brain:** `Voyara.Infrastructure.csproj` references `Microsoft.EntityFrameworkCore.SqlServer` and `appsettings.json` uses a SQL Server connection string, while `InfrastructureServiceExtensions`, `GuideRequestRepository`, and `CountryConfiguration` use PostgreSQL (`UseNpgsql`, `pg_advisory_xact_lock`, `"IsDeleted" = false`). Zero EF Core migrations exist.
- **Unmapped Modules & Missing DI Registrations:** `Trip`, `Journey`, `Conversation`, `CostEstimate`, `Notification`, and `LocalInfo` entities have no `DbSet<T>` in `VoyaraDbContext` and no `IEntityTypeConfiguration<T>` classes. Core repositories (`IUserRepository`, `ITripRepository`, `IJourneyRepository`, etc.) and `ITokenService` / `IPasswordHasher` / `JwtOptions` are not registered in `InfrastructureServiceExtensions`.
- **Critical Security Vulnerabilities (Unauthenticated Access & IDOR):** `TripsController`, `JourneysController`, `AssistantController`, and `RecommendationsController` lack `[Authorize]`, and 13+ Application handlers use an inverted `_currentUser.UserId.HasValue && ...` check that **allows anonymous callers to read, update, delete, and share private trips and AI conversations**.
- **Broken Infrastructure Pipelines:** `CachingBehavior` has a generic type constraint mismatch (bypassing caching entirely) and `Result<T>` cannot be deserialized by `System.Text.Json`. `Worker` (Outbox processor) is never registered in `Voyara.Worker/Program.cs`. `GuidesController` is duplicated across two namespaces on the exact same route (`api/v1/guides`).
- **Minimal Test Coverage:** `Voyara.ArchitectureTests` contains **0 test files**, and `Voyara.Application.UnitTests` contains only **4 test files** (none of which compile while `Voyara.Application` is broken).

---

## 2. Repository Structure and Architecture Overview

| Project | Role | C# Files | Dependencies |
|---|---|---:|---|
| `src/Voyara.SharedKernel` | Base entities (`BaseEntity`, `AuditableEntity`, `AggregateRoot`), `ValueObject`, `Result`/`Error`, `Guard`, `IDomainEvent` | 10 | None |
| `src/Voyara.Domain` | Entities, aggregates, value objects, enums, domain events, repository interfaces | 142 | `Voyara.SharedKernel` |
| `src/Voyara.Application` | CQRS commands/queries, MediatR pipeline behaviors, FluentValidation, Mapster, DTOs, abstractions | 411 | `Voyara.Domain`, `Voyara.SharedKernel` |
| `src/Voyara.Infrastructure` | EF Core `VoyaraDbContext`, repositories, outbox, Redis cache, JWT/Identity, local file storage, AI/currency stubs | 106 | `Voyara.Application`, `Voyara.Domain`, `Voyara.SharedKernel`, `Microsoft.AspNetCore.App` |
| `src/Voyara.Api` | ASP.NET Core Web API, controllers, contracts, JWT auth, SignalR `ChatHub`, Swagger, OpenTelemetry | 51 | `Voyara.Application`, `Voyara.Infrastructure` |
| `src/Voyara.Worker` | Background worker host (`GuideRequestExpirationWorker`, un-wired `Worker`) | 3 | `Voyara.Application`, `Voyara.Infrastructure` |
| `tests/Voyara.ArchitectureTests` | NetArchTest project (empty) | 0 | All `src/*` projects |
| `tests/Voyara.Application.UnitTests` | xUnit unit tests (Catalog, Geography, Identity/City domain) | 4 | `Voyara.Application` |

---

## 3. SonarQube Findings

**Status:** **No SonarQube issues, exports, or scanner configuration files (`sonar-project.properties`, SARIF, or JSON/CSV issue lists) were provided in the prompt or found in the repository.**

Per audit instructions, no SonarQube findings have been fabricated. If a SonarQube report is supplied in a follow-up pass, each rule ID can be cross-referenced against the verified findings below (many of which correspond directly to standard Roslyn/SonarQube C# rules such as `S1128` unused/duplicate usings, `S1075` hardcoded paths, `S4487` unread fields, `S2699` missing assertions, and security hotspots `S5122` / `S4502` / `S2068`).

---

## 4. Verified Bugs

### `BUG-01`: Solution Build Failure in `Voyara.Application` (Command/Handler Mismatch & Orphaned Handler)
- **Category:** Build / Compilation Bug
- **Severity:** Critical
- **File Paths & Lines:**
  - `src/Voyara.Application/Localization/Commands/CreateLanguageCommand.cs` (Line 8)
  - `src/Voyara.Application/Localization/Commands/CreateLanguageCommandHandler.cs` (Lines 9–10)
  - `src/Voyara.Application/Guides/Queries/GetGuideDocument/GetGuideDocumentQueryHandler.cs` (Lines 10–18, 29)
- **Evidence:**
  - `CreateLanguageCommand` implements `ICommand` (`IRequest<Result>`), while `CreateLanguageCommandHandler` implements `IRequestHandler<CreateLanguageCommand, Result<Guid>>` → **CS0311**.
  - `GetGuideDocumentQueryHandler` references `GetGuideDocumentQuery`, `GuideDocumentFile`, and `IGuideDocumentRepository`, none of which exist in the repository → **CS0246** (6 errors).
- **Explanation:** `dotnet build Voyara.sln --no-restore -v q` fails with 7 errors, blocking compilation of `Voyara.Application`, `Voyara.Infrastructure`, `Voyara.Api`, `Voyara.Worker`, and all test projects.
- **Recommended Solution:** Change `CreateLanguageCommand` to implement `ICommand<Guid>`, and either restore/implement `GetGuideDocumentQuery`, `GuideDocumentFile`, and `IGuideDocumentRepository` or remove the orphaned handler.
- **Suggested Code Example:**
  ```csharp
  public sealed record CreateLanguageCommand(
      string Code,
      string Name,
      bool IsRtl) : ICommand<Guid>;
  ```
- **Confidence:** High (directly observed via `dotnet build`).

---

### `BUG-02`: `CityId` Type Mismatch (`int` vs `Guid`) in Catalog Commands & Tests
- **Category:** Type Mismatch / Compilation Bug
- **Severity:** Critical
- **File Paths & Lines:**
  - `src/Voyara.Application/Catalog/Commands/CreateDestination/CreateDestinationCommand.cs` (Line 8)
  - `src/Voyara.Application/Catalog/Commands/CreateDestination/CreateDestinationCommandHandler.cs` (Lines 32–34)
  - `src/Voyara.Domain/Entities/Catalog/Destination.cs` (Lines 58, 120)
  - `tests/Voyara.Application.UnitTests/Catalog/DestinationsHandlersTests.cs` (Lines 23, 49, 61, 68)
- **Evidence:** `CreateDestinationCommand` declares `int CityId`, and `CreateDestinationCommandHandler` passes `request.CityId` into `Destination.Create(GeoPoint, Guid cityId, ...)`.
- **Explanation:** `City` uses `Guid Id` (inherited from `BaseEntity`), and `Destination.CityId` is `Guid`. Passing `int` fails type checking.
- **Recommended Solution:** Update `CreateDestinationCommand` (and `UpdateDestinationCommand` / API contracts / tests) to use `Guid CityId`.
- **Suggested Code Example:**
  ```csharp
  public sealed record CreateDestinationCommand(
      Guid CityId,
      Guid CategoryId,
      int EstimatedVisitMinutes,
      string LanguageCode,
      string Name,
      string? Description,
      string? CultureNotes,
      double Latitude,
      double Longitude) : ICommand<Guid>;
  ```
- **Confidence:** High.

---

### `BUG-03`: Duplicate `GuidesController` on Identical Route (`api/v1/guides`)
- **Category:** Routing / Runtime Crash
- **Severity:** Critical
- **File Paths & Lines:**
  - `src/Voyara.Api/Controllers/Guide/GuidesController.cs` (Lines 15–16)
  - `src/Voyara.Api/Controllers/Guides/GuidesController.cs` (Lines 18–19)
- **Evidence:** Both classes are named `GuidesController`, both have `[Route("api/v1/guides")]`, and both define `[HttpGet] GetApproved(...)`, `[HttpGet("{id:guid}")] GetById(...)`, `[HttpGet("me")] GetMine(...)`, `[HttpPost("profile")] Create(...)`, `[HttpPut("profile")] Update(...)`, and `[HttpPost("profile/submit")] Submit(...)`.
- **Explanation:** At runtime, ASP.NET Core endpoint routing throws `AmbiguousMatchException` on requests to `api/v1/guides`, and Swashbuckle fails to generate Swagger/OpenAPI documentation due to conflicting paths/methods.
- **Recommended Solution:** Consolidate into a single `GuidesController` under `Controllers/Guides/GuidesController.cs` and delete the duplicate under `Controllers/Guide/`.
- **Confidence:** High.

---

### `BUG-04`: `CachingBehavior` Generic Constraint Mismatch & Non-Deserializable `Result<T>`
- **Category:** Pipeline / Serialization Bug
- **Severity:** High
- **File Paths & Lines:**
  - `src/Voyara.Application/Behaviors/CachingBehavior.cs` (Lines 9–10, 20, 28)
  - `src/Voyara.Application/Abstractions/Messaging/ICachedQuery.cs` (Line 4)
  - `src/Voyara.Application/Abstractions/Messaging/IQuery.cs` (Line 7)
  - `src/Voyara.SharedKernel/Results/ResultT.cs` (Lines 6–14)
  - `src/Voyara.Infrastructure/Caching/RedisCacheService.cs` (Line 22)
- **Evidence:**
  - `GetDestinationByIdQuery : ICachedQuery<DestinationResponse>`, which inherits `IQuery<DestinationResponse>` → `IRequest<Result<DestinationResponse>>`. Thus MediatR's `TResponse` is `Result<DestinationResponse>`, whereas `CachingBehavior<TRequest, TResponse>` constrains `where TRequest : ICachedQuery<TResponse>`.
  - `Result<TValue>` has only an `internal` constructor and read-only properties (`IsSuccess`, `Error`, `Value`).
- **Explanation:**
  1. Because `GetDestinationByIdQuery` does not implement `ICachedQuery<Result<DestinationResponse>>`, `CachingBehavior` never matches the MediatR pipeline and **caching is completely bypassed**.
  2. Even if the constraint were fixed, `RedisCacheService.GetAsync<T>` calls `JsonSerializer.Deserialize<T>(value!)`, which throws `NotSupportedException` for `Result<TValue>` because it lacks a public parameterless or `[JsonConstructor]` constructor.
- **Recommended Solution:** Introduce a non-generic `ICachedQuery` marker interface (with `CacheKey`, `Expiration`, `Tags`) for `CachingBehavior`, and cache the inner `Value` (or add a `[JsonConstructor]` / custom DTO wrapper) instead of serializing `Result<TValue>` directly.
- **Suggested Code Example:**
  ```csharp
  public interface ICachedQuery
  {
      string CacheKey { get; }
      TimeSpan? Expiration { get; }
      IReadOnlyCollection<string> Tags { get; }
  }
  ```
- **Confidence:** High.

---

### `BUG-05`: Outbox `Worker` Is Never Registered in `Voyara.Worker`
- **Category:** Background Processing Bug
- **Severity:** Critical
- **File Paths & Lines:**
  - `src/Voyara.Worker/Program.cs` (Lines 7–11)
  - `src/Voyara.Worker/Worker.cs` (Line 9)
- **Evidence:** `Voyara.Worker/Program.cs` registers `builder.Services.AddHostedService<GuideRequestExpirationWorker>();` (Line 9) but never registers `Worker`.
- **Explanation:** `OutboxInterceptor` writes domain events into `OutboxMessages`, and `OutboxProcessor` is registered in DI, but `Worker` (which polls `IOutboxProcessor.ProcessPendingAsync`) never runs. Domain events are persisted to the outbox table and never published.
- **Recommended Solution:** Register `builder.Services.AddHostedService<Worker>();` in `Voyara.Worker/Program.cs`.
- **Confidence:** High.

---

### `BUG-06`: Missing DI Registrations for Core Repositories, Identity Services, and `JwtOptions`
- **Category:** Dependency Injection / Startup Failure
- **Severity:** Critical
- **File Paths & Lines:**
  - `src/Voyara.Infrastructure/DependencyInjection/InfrastructureServiceExtensions.cs` (Lines 51–160)
  - `src/Voyara.Infrastructure/Identity/JwtTokenService.cs` (Lines 25, 37–41)
- **Evidence:** `InfrastructureServiceExtensions` does not register `IUserRepository`, `IRoleRepository`, `ITripRepository`, `IJourneyRepository`, `IGuideRequestRepository`, `ICityRepository`, `ICountryRepository`, `IConversationRepository`, `IPasswordHasher`, or `ITokenService`, nor does it bind `JwtOptions` via `AddOptions<JwtOptions>()`.
- **Explanation:** Resolving MediatR handlers for Auth, Trips, Journeys, Guides, Geography, or AI Assistant will throw `InvalidOperationException` (unable to resolve service). Even if `ITokenService` were registered, `IOptions<JwtOptions>` would resolve with `SigningKey == ""`, causing `JwtTokenService.CreateAccessToken` to throw.
- **Recommended Solution:** Register all repository implementations, `IPasswordHasher`, `ITokenService`, and bind `JwtOptions` with `ValidateDataAnnotations` / startup validation.
- **Confidence:** High.

---

### `BUG-07`: `Journey.MoveItem` Leaves Stale `JourneyItem.JourneyDayId`
- **Category:** Domain Logic Bug
- **Severity:** High
- **File Paths & Lines:**
  - `src/Voyara.Domain/Entities/TripAndJourney/Journey.cs` (Lines 150–182)
  - `src/Voyara.Domain/Entities/TripAndJourney/JourneyDay.cs` (Lines 88–94)
  - `src/Voyara.Domain/Entities/TripAndJourney/JourneyItem.cs` (Lines 21, 160–167)
- **Evidence:** `Journey.MoveItem` removes `foundItem` from its source `JourneyDay` and calls `targetDay.InsertItem(foundItem, newOrder)`. `InsertItem` calls `item.UpdateSortOrder(order)` but never updates `item.JourneyDayId` to `targetDay.Id`.
- **Explanation:** Moving an item between days leaves `JourneyItem.JourneyDayId` pointing to the old `JourneyDay.Id`, creating inconsistent state in memory and potential FK/tracking conflicts in EF Core.
- **Recommended Solution:** Add an `internal void MoveToDay(Guid journeyDayId, int sortOrder)` method on `JourneyItem` and call it inside `JourneyDay.InsertItem`.
- **Confidence:** High.

---

### `BUG-08`: `Country.Id` Shadows `BaseEntity.Id`, Breaking Entity Equality
- **Category:** Domain Logic Bug
- **Severity:** High
- **File Paths & Lines:**
  - `src/Voyara.Domain/Entities/Geography/Country.cs` (Line 13)
  - `src/Voyara.SharedKernel/Entities/BaseEntity.cs` (Lines 9, 17–28)
- **Evidence:** `Country` declares `public new int Id { get; private set; }` while inheriting `AuditableEntity` -> `BaseEntity` (which has `public Guid Id`).
- **Explanation:** `BaseEntity.Equals` and `GetHashCode` compare `BaseEntity.Id` (`Guid`), not the shadowed `int Id`. Two `Country` instances with the same `int Id` loaded from EF Core will have different `Guid.NewGuid()` values on the hidden `BaseEntity.Id` and will never compare equal.
- **Recommended Solution:** Either standardize `Country.Id` to `Guid` (matching `City` and `Destination`) or override `Equals`/`GetHashCode` on `Country` (or introduce `BaseEntity<TKey>`).
- **Confidence:** High.

---

## 5. Security Findings

### `SEC-01`: Critical Authentication Bypass & IDOR via Inverted `UserId.HasValue` Checks
- **Category:** Broken Access Control / IDOR (OWASP A01:2021)
- **Severity:** Critical
- **File Paths & Lines:**
  - `src/Voyara.Api/Controllers/Planning/TripsController.cs` (Line 19 — no `[Authorize]`)
  - `src/Voyara.Api/Controllers/AiAssistant/AssistantController.cs` (Line 18 — no `[Authorize]`)
  - `src/Voyara.Application/Trips/Queries/GetTripById/GetTripByIdQueryHandler.cs` (Lines 39–47)
  - `src/Voyara.Application/Trips/Commands/UpdateTrip/UpdateTripCommandHandler.cs` (Lines 42–49)
  - `src/Voyara.Application/Trips/Commands/DeleteTrip/DeleteTripCommandHandler.cs` (Lines 42–49)
  - `src/Voyara.Application/Trips/Commands/ShareTrip/ShareTripCommandHandler.cs` (Lines 43–50)
  - `src/Voyara.Application/AiAssistant/Queries/GetConversationById/GetConversationByIdQueryHandler.cs` (Lines 40–44)
  - *(Same pattern verified in `RevokeTripShareCommandHandler`, `GetMyTripsQueryHandler`, `ArchiveConversationCommandHandler`, `SendMessageToAssistantCommandHandler`, `UpdateConversationRequirementsCommandHandler`, `GetConversationContextQueryHandler`, `RequestTravelRecommendationsCommandHandler`.)*
- **Evidence:**
  ```csharp
  if (trip.Visibility == Visibility.Private &&
      _currentUser.UserId.HasValue &&
      _currentUser.UserId.Value != trip.UserId &&
      !_currentUser.IsInRole("Admin"))
  {
      return Result.Failure<TripResponse>(Error.Unauthorized(...));
  }
  ```
- **Explanation:** When an unauthenticated attacker calls `GET/PUT/DELETE /api/v1/trips/{id}` or `GET/POST /api/v1/assistant/conversations/{id}`, `_currentUser.UserId.HasValue` is `false`. The `if` block is skipped, granting anonymous callers full read/write/delete/share access to private trips (including active share tokens!) and private AI conversations.
- **Recommended Solution:**
  1. Add `[Authorize]` to `TripsController`, `JourneysController`, `AssistantController`, and `RecommendationsController` (using `[AllowAnonymous]` only on intentionally public endpoints like `GetSharedTripByToken`).
  2. Fail closed in handlers when `_currentUser.UserId is not { } userId`.
- **Suggested Code Example:**
  ```csharp
  if (_currentUser.UserId is not { } userId)
  {
      return Result.Failure<TripResponse>(Error.Unauthenticated(
          "Auth.Required", "Authentication is required."));
  }

  if (trip.Visibility == Visibility.Private && userId != trip.UserId && !_currentUser.IsInRole("Admin"))
  {
      return Result.Failure<TripResponse>(Error.Unauthorized(
          "Trip.Forbidden", "You do not have permission to view this trip."));
  }
  ```
- **Confidence:** High.

---

### `SEC-02`: Unauthenticated & Unauthorized Mutations on `JourneysController`
- **Category:** Broken Access Control / IDOR (OWASP A01:2021)
- **Severity:** Critical
- **File Paths & Lines:**
  - `src/Voyara.Api/Controllers/Planning/JourneysController.cs` (Lines 24–224 — no `[Authorize]`)
  - `src/Voyara.Application/Planning/Queries/GetJourneyById/GetJourneyByIdQueryHandler.cs` (Lines 11–36)
  - `src/Voyara.Application/Planning/Commands/AddJourneyItem/AddJourneyItemCommandHandler.cs` (Lines 13–60)
  - `src/Voyara.Application/Planning/Commands/MoveJourneyItem/MoveJourneyItemCommandHandler.cs` (Lines 11–56)
  - *(Also `CustomizeJourneyCommandHandler`, `GenerateJourneyCommandHandler`, `RemoveJourneyItemCommandHandler`, `UpdateJourneyCommandHandler`.)*
- **Evidence:** None of the listed handlers inject `ICurrentUser` or verify trip/journey ownership, and `JourneysController` has no `[Authorize]` attribute.
- **Explanation:** Any anonymous user can read, modify, reorder, or delete items in any journey by guessing or enumerating `Guid` IDs.
- **Recommended Solution:** Require `[Authorize]` on `JourneysController` and enforce ownership verification against the parent `Trip.UserId` (or `Journey.UserId`) in every command/query handler.
- **Confidence:** High.

---

### `SEC-03`: Missing Rate Limiting on Authentication & LLM Endpoints
- **Category:** Availability / Brute-Force Protection (OWASP A07:2021)
- **Severity:** High
- **File Paths & Lines:**
  - `src/Voyara.Api/Controllers/Identity/AuthController.cs` (Lines 12–46)
  - `src/Voyara.Api/Controllers/AiAssistant/AssistantController.cs` (Lines 18–148)
  - `src/Voyara.Api/Program.cs` (Lines 15–36)
- **Evidence:** No `AddRateLimiter` / `UseRateLimiter` middleware or `[EnableRateLimiting]` attributes are configured anywhere in `Voyara.Api`.
- **Explanation:** `/api/v1/auth/login`, `/register`, and `/refresh` are exposed without throttling, enabling credential stuffing/brute-force attacks. LLM endpoints on `AssistantController` are similarly unprotected from resource exhaustion.
- **Recommended Solution:** Configure ASP.NET Core `AddRateLimiter` with fixed/sliding window policies per IP/user on auth and AI endpoints.
- **Confidence:** High.

---

### `SEC-04`: `PipelineResultFactory` Crashes on Non-`Result` MediatR Responses
- **Category:** Reliability / DoS Risk
- **Severity:** Medium
- **File Paths & Lines:**
  - `src/Voyara.Application/Behaviors/PipelineResultFactory.cs` (Lines 17–26)
- **Evidence:** `var valueType = typeof(TResponse).GetGenericArguments()[0];`
- **Explanation:** If a MediatR request returns a non-generic type other than `Result` (e.g., `bool` or `Unit`), `GetGenericArguments()[0]` throws `IndexOutOfRangeException` inside `ValidationBehavior` or `AuthorizationBehavior`.
- **Recommended Solution:** Validate `typeof(TResponse).IsGenericType && typeof(TResponse).GetGenericTypeDefinition() == typeof(Result<>)` and throw a descriptive `InvalidOperationException` (or enforce `TResponse : Result` constraint) if violated.
- **Confidence:** High.

---

### `SEC-05`: Potential Risks & Hardening Recommendations (Unconfirmed / Context-Dependent)
- **CORS Policy Missing (`Program.cs`):** No `AddCors` / `UseCors` is configured; if browser clients connect to SignalR (`/hubs/chat`) or the REST API cross-origin, ensure an explicit origin allowlist is used (never `AllowAnyOrigin()` with `AllowCredentials()`).
- **SignalR Query-String Token (`ApiServiceExtensions.cs:59-68`):** Accepting `access_token` in the query string for `/hubs/chat` is standard for WebSockets, but ensure server access logs do not log query strings in plaintext.
- **Local File Storage (`LocalFileStorage.cs:17-24`):** Uses `Path.GetFileName(fileName)` (which prevents `../` path traversal), but lacks filename uniqueness (concurrent uploads with the same name overwrite each other) and content-type/magic-byte validation.

---

## 6. DDD Violations

| ID | Severity | File & Line | Evidence & Explanation | Recommended Solution | Confidence |
|---|---|---|---|---|---|
| `DDD-01` | High | `src/Voyara.SharedKernel/Entities/AuditableEntity.cs:9-21` | `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, and `IsDeleted` all have `public set;`. Any layer can tamper with audit trails or soft-delete flags directly. | Change setters to `protected set;` or `internal set;` (updated via `AuditInterceptor` or explicit domain methods like `MarkDeleted()`). | High |
| `DDD-02` | High | `src/Voyara.Domain/Entities/Identity/User.cs:9` | `User` inherits `AuditableEntity` instead of `AggregateRoot`, even though it manages `_roles`, `_refreshTokens`, and `TouristProfile`. Cannot raise domain events (`UserRegistered`, `PasswordChanged`, `UserDeactivated`). | Inherit `AggregateRoot` and raise lifecycle domain events. | High |
| `DDD-03` | High | `src/Voyara.Domain/Entities/TripAndJourney/Trip.cs:168`, `Journey.cs:231` | `Trip.ChangeStatus(TripStatus)` and `Journey.ChangeStatus(JourneyStatus)` allow unrestricted transitions (e.g., `Completed` → `Draft`). `UpdateTitle` also accepts empty strings despite `Journey.Validate()` requiring non-empty titles. | Replace raw `ChangeStatus` with explicit state-transition methods enforcing valid state machines; validate non-empty titles in `UpdateTitle`. | High |
| `DDD-04` | High | `src/Voyara.Domain/Entities/TripAndJourney/Trip.cs:30,72`, `GuideRequest.cs:71,97,102` | Cross-aggregate navigation properties (`Trip.User`, `Trip.Journey`, `GuideRequest.GuideProfile`, `GuideRequest.User`, `GuideRequest.Destinations`) couple separate aggregates and encourage multi-aggregate loading/mutation. | Reference external aggregates by ID (`Guid`) only, or limit navigation properties to read-only projection needs if strictly required by EF Core. | High |
| `DDD-05` | High | `src/Voyara.Domain/Entities/Geography/Country.cs:38`, `GuideRequest.cs:102`, `SafetyGuide.cs:9` | Mutable collections exposed publicly: `ICollection<City> Cities`, `ICollection<Destination> Destinations`, `List<string> Steps`. External callers can call `.Add()`/`.Clear()` bypassing aggregate invariants. | Back with `private readonly List<T>` and expose `IReadOnlyCollection<T>`. | High |
| `DDD-06` | Medium | `src/Voyara.Domain/Entities/TripAndJourney/JourneyDay.cs:58,70,88`, `JourneyItem.cs:111,134,144` | Child entity factory methods and mutators (`JourneyDay.Create`, `AddItem`, `InsertItem`, `JourneyItem.Create`, `MarkVisited`, `UpdateSchedule`) are `public`, allowing callers to bypass `Journey` aggregate root invariants. | Make child constructors/mutators `internal` so all mutations flow through `Journey`. | High |
| `DDD-07` | Medium | `src/Voyara.Domain/Repositories/Guides/*` | 9 child-entity repository interfaces exist (`IChatMessageRepository`, `IChatThreadRepository`, `IGuideAvailabilityRepository`, `IGuideExpertiseRepository`, `IGuideLanguageRepository`, `IGuidePricingRepository`, `IGuideReviewRepository`, `IGuideSessionRepository`, `IGuideTimeOffRepository`). | Remove child-entity repositories; load and persist child entities exclusively through their aggregate roots (`GuideProfile`, `GuideRequest`). | High |
| `DDD-08` | Medium | `src/Voyara.Domain/Entities/CostEstimation/CostEstimate.cs:40` (and `Review.cs`, `Favorite.cs`, `PlaceSuggestion.cs`, `Report.cs`, `Destination.cs`) | Direct calls to `DateTimeOffset.UtcNow` / `DateTime.UtcNow` inside domain entities hinder deterministic unit testing of time-dependent invariants (e.g., expiration, review windows). | Accept `DateTimeOffset now` as a parameter in domain factory/mutation methods (consistent with `User.ChangePassword(newHash, now)`). | High |

---

## 7. Clean Architecture Violations

| ID | Severity | File & Line | Evidence & Explanation | Recommended Solution | Confidence |
|---|---|---|---|---|---|
| `CA-01` | High | `src/Voyara.Infrastructure/Voyara.Infrastructure.csproj:8` | `Voyara.Infrastructure` declares `<FrameworkReference Include="Microsoft.AspNetCore.App" />` solely for `CurrentUser` (`IHttpContextAccessor`) and `IdentityPasswordHasher`. This couples Infrastructure to ASP.NET Core (even when hosted in `Voyara.Worker`). | Move `CurrentUser` (and HTTP-specific concerns) to `Voyara.Api`, or reference only `Microsoft.AspNetCore.Http.Abstractions` / `Microsoft.Extensions.Identity.Core`. | High |
| `CA-02` | Medium | `src/Voyara.Api/Controllers/Catalog/AdminDestinationsController.cs:17-26` | Controller actions accept Application MediatR commands (`CreateDestinationCommand`, `UpdateDestinationCommand`) directly as `[FromBody]` parameters instead of API `Contracts/*` DTOs. | Introduce `Contracts/Catalog/*Request.cs` DTOs and map to MediatR commands, matching other controllers. | High |
| `CA-03` | Medium | `src/Voyara.Infrastructure/Persistence/Repositories/Guides/GuideRequestRepository.cs:84-100` | PostgreSQL-specific `IsNpgsql()` and `pg_advisory_xact_lock` SQL leaked into repository implementation, coupled with `TransactionBehavior` assumptions. | Abstract distributed/per-guide locking behind a dedicated Infrastructure lock service or align provider configuration cleanly. | High |
| `CA-04` | Low | `src/Voyara.Application/Localization/Queries/` | `DeleteLanguageCommand.cs` and `UpdateLanguageCommand.cs` (and handlers) are placed inside the `Queries` directory instead of `Commands`. | Move command files into `Localization/Commands/`. | High |

---

## 8. EF Core Issues

### `EF-01`: Database Provider Split-Brain (SQL Server vs PostgreSQL) & Missing Migrations
- **Category:** Persistence / Configuration
- **Severity:** Critical
- **File Paths & Lines:**
  - `src/Voyara.Infrastructure/Voyara.Infrastructure.csproj` (Lines 14–15: `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.SqlServer.NetTopologySuite`)
  - `src/Voyara.Api/appsettings.json` (Line 3: `Server=localhost;Database=Voyara;Trusted_Connection=True;...`)
  - `src/Voyara.Infrastructure/DependencyInjection/InfrastructureServiceExtensions.cs` (Line 79: `options.UseNpgsql(...)`)
  - `src/Voyara.Infrastructure/Persistence/Configurations/Geography/CountryConfiguration.cs` (Line 71: `.HasFilter("\"IsDeleted\" = false")`)
  - `src/Voyara.Infrastructure/Persistence/Repositories/Guides/GuideRequestRepository.cs` (Lines 84, 100: `IsNpgsql()`, `pg_advisory_xact_lock`)
  - `src/Voyara.Infrastructure/Persistence/Migrations/` (0 migration files)
- **Explanation:** Half the codebase targets SQL Server and the other half targets PostgreSQL (`Npgsql`), while `Npgsql.EntityFrameworkCore.PostgreSQL` is not even referenced in `.csproj`. No EF Core migrations exist to create the schema.
- **Recommended Solution:** Standardize on one provider (PostgreSQL or SQL Server), align packages, connection strings, SQL filters, and lock mechanisms, and generate initial EF Core migrations.
- **Confidence:** High.

---

### `EF-02`: Entire Domain Modules Unmapped in `VoyaraDbContext` & Missing Configurations
- **Category:** Persistence / Runtime Failure
- **Severity:** Critical
- **File Paths & Lines:**
  - `src/Voyara.Infrastructure/Persistence/VoyaraDbContext.cs` (Lines 26–83)
  - `src/Voyara.Infrastructure/Persistence/Configurations/` (missing `TripAndJourney`, `AiAssistant`, `CostEstimation`, `Notifications`, `LocalInfo` folders)
- **Evidence:** `VoyaraDbContext` has no `DbSet<T>` for `Trip`, `TripShare`, `Journey`, `JourneyDay`, `JourneyItem`, `Conversation`, `Message`, `CostEstimate`, `Notification`, `SafetyGuide`, etc., and no `IEntityTypeConfiguration<T>` classes exist for them.
- **Explanation:** Any query via `_context.Set<Trip>()` or `_context.Set<Journey>()` (e.g., `TripRepository`, `JourneyRepository`) will fail at runtime because these entities are not part of the EF Core model. Furthermore, `Journey.Days` and `JourneyDay.Items` return computed `ReadOnlyCollection<T>` copies from LINQ (`_days.OrderBy(...).ToList().AsReadOnly()`), which EF Core cannot populate without explicit `HasField("_days").UsePropertyAccessMode(PropertyAccessMode.Field)` configuration.
- **Recommended Solution:** Add `IEntityTypeConfiguration<T>` classes for all remaining modules, register `DbSet<T>` properties on `VoyaraDbContext`, and configure backing fields explicitly.
- **Confidence:** High.

---

### `EF-03`: `UnitOfWork.CommitTransactionAsync` Does Not Call `SaveChangesAsync` & Overwrites Active Transactions
- **Category:** Persistence / Transaction Management
- **Severity:** Medium
- **File Paths & Lines:**
  - `src/Voyara.Infrastructure/Persistence/UnitOfWork.cs` (Lines 20–34)
  - `src/Voyara.Application/Behaviors/TransactionBehavior.cs` (Lines 21–35)
- **Evidence:** `UnitOfWork.BeginTransactionAsync` unconditionally assigns `_transaction = await _context.Database.BeginTransactionAsync(...)` without checking for an existing transaction. `CommitTransactionAsync` commits `_transaction` without calling `SaveChangesAsync`.
- **Explanation:** If a handler forgets to call `_unitOfWork.SaveChangesAsync()`, `TransactionBehavior` silently commits an empty transaction. If a nested command runs, `_transaction` is overwritten and leaked.
- **Recommended Solution:** Guard against nested transactions (`if (_transaction is not null) return;` or track depth) and ensure `SaveChangesAsync` is consistently invoked or enforced.
- **Confidence:** High.

---

### `EF-04`: Missing `.AsNoTracking()` on Read-Only Repository Queries & `DateTime.UtcNow` in LINQ
- **Category:** EF Core Query Behavior
- **Severity:** Medium
- **File Paths & Lines:**
  - `src/Voyara.Infrastructure/Persistence/Repositories/TripAndJourney/TripRepository.cs` (Lines 43–68, 76)
  - `src/Voyara.Infrastructure/Persistence/Repositories/TripAndJourney/JourneyRepository.cs` (Lines 46–67)
- **Evidence:** `TripRepository.GetPagedByUserIdAsync` and `JourneyRepository.GetRecommendedCandidatesAsync` are read-only queries without `.AsNoTracking()`. `TripRepository.GetByShareTokenAsync` (Line 76) evaluates `DateTime.UtcNow` inside the LINQ predicate.
- **Recommended Solution:** Add `.AsNoTracking()` to read-only list/paged queries and pass `DateTimeOffset now` (from `IDateTime`) into `GetByShareTokenAsync`.
- **Confidence:** High.

---

## 9. Performance Issues

| ID | Severity | File & Line | Evidence & Explanation | Recommended Solution | Confidence |
|---|---|---|---|---|---|
| `PERF-01` | Medium | `src/Voyara.Domain/Entities/TripAndJourney/Journey.cs:54`, `JourneyDay.cs:38` | `Days => _days.OrderBy(d => d.DayNumber).ToList().AsReadOnly()` and `Items => _items.OrderBy(i => i.SortOrder).ToList().AsReadOnly()` allocate and sort a new `List<T>` on every property access. | Keep `_days` / `_items` sorted on mutation (`AddItem`, `InsertItem`) and return `_days.AsReadOnly()`. | High |
| `PERF-02` | Medium | `src/Voyara.Infrastructure/Persistence/Outbox/OutboxProcessor.cs:36-40,55-60` | Outbox messages that permanently fail deserialization or handler execution have no max retry count / dead-letter state and are re-queried and retried indefinitely every hour. Additionally, `OutboxProcessor` is single-instance without `FOR UPDATE SKIP LOCKED` / row locking if scaled horizontally. | Add a `MaxAttempts` threshold + `DeadLetteredAt` state, and use row-level locking (`SKIP LOCKED`) if multiple worker instances run. | High |
| `PERF-03` | Medium | `src/Voyara.Infrastructure/DependencyInjection/InfrastructureServiceExtensions.cs:133-144` | `IAiProvider` is wired with `new StubAiProvider()` and `IExchangeRateProvider` with `new StubExchangeRateProvider()`, bypassing `OllamaAiProvider` and real exchange rates. | Wire `OllamaAiProvider` via `AddHttpClient<IAiProvider, OllamaAiProvider>()` based on configuration/environment. | High |

---

## 10. Missing Test Scenarios

`tests/Voyara.ArchitectureTests` has **0 `.cs` files** (despite referencing `NetArchTest.Rules`), and `tests/Voyara.Application.UnitTests` has only **4 `.cs` files**.

### Critical Missing Test Coverage
1. **Architecture Tests (`Voyara.ArchitectureTests`):**
   - Domain has zero dependencies on Application, Infrastructure, or API.
   - Application has zero dependencies on Infrastructure or API.
   - All `AggregateRoot` classes have private constructors and no public setters on collections.
   - All Controllers inherit `BaseApiController` and have explicit `[Authorize]` or `[AllowAnonymous]`.
2. **Security & Authorization Tests:**
   - Unauthenticated requests to `TripsController`, `JourneysController`, `AssistantController`, `RecommendationsController` return `401 Unauthorized`.
   - Cross-user IDOR attempts (`User A` reading/updating/deleting/sharing `User B`'s Trip, Journey, Conversation, GuideRequest) return `403 Forbidden`.
3. **Domain Invariant Tests:**
   - `Journey.MoveItem` updates `JourneyDayId` and reorders items.
   - `Trip` and `Journey` status transition state machines.
   - `GuideRequest` concurrency / expiration / acceptance slot-overlap rules.
   - `Review`, `Favorite`, `PlaceSuggestion`, `Report` domain event raising.
4. **Application & Pipeline Integration Tests:**
   - `ValidationBehavior`, `AuthorizationBehavior`, `TransactionBehavior` (commit on success, rollback on `Result.Failure` and exception), and `CachingBehavior` + `RedisCacheService` round-trip serialization.
   - `AuthController` registration, login, refresh token rotation, reuse detection, and logout.
   - `OutboxInterceptor` + `OutboxProcessor` end-to-end event publishing.

---

## 11. Code Quality Issues

| ID | Severity | File & Line | Evidence & Explanation | Recommended Solution | Confidence |
|---|---|---|---|---|---|
| `QUAL-01` | Low | `src/Voyara.Infrastructure/DependencyInjection/InfrastructureServiceExtensions.cs:35-39` | Duplicate `using` directives (`Voyara.Domain.Repositories.Moderation`, `Voyara.Infrastructure.Persistence.Repositories.Moderation`, `Voyara.Domain.Repositories.Guides`, `Voyara.Application.Guides`). | Remove duplicate `using` statements. | High |
| `QUAL-02` | Low | `src/Voyara.Domain/Entities/Geography/Country.cs:18` | Property named `IsCode` instead of `IsoCode` (mapped via `.HasColumnName("IsoCode")` in `CountryConfiguration.cs:24`). | Rename property to `IsoCode`. | High |
| `QUAL-03` | Low | `src/Voyara.Domain/Repositories/Community/IFavoriteRepository.cs:35-36` | Compiler warnings `CS1573` for missing `<param name="skip">` and `<param name="take">` XML doc tags. | Add missing XML `<param>` tags. | High |
| `QUAL-04` | Medium | `src/Voyara.Api/Controllers/Guide/` vs `Guides/` | Inconsistent singular/plural folder naming (`Controllers/Guide` vs `Controllers/Guides`, `Contracts/Guide` vs `Contracts/Guides`, `Configurations/Culture&Rule` vs `CultureandRules` vs `Culture_Rules`). | Standardize folder and namespace naming conventions across all layers. | High |

---

## 12. Recommended Fixes Summary

1. **Unblock Compilation:** Fix `CreateLanguageCommand : ICommand<Guid>`, resolve `CreateDestinationCommand.CityId` (`Guid`), and remove or complete `GetGuideDocumentQueryHandler`.
2. **Eliminate Security Vulnerabilities:** Add `[Authorize]` to `TripsController`, `JourneysController`, `AssistantController`, and `RecommendationsController`; replace all `_currentUser.UserId.HasValue && ...` checks with fail-closed `_currentUser.UserId is not { } userId` guards; add `ICurrentUser` ownership checks to all `Planning` handlers; add rate limiting.
3. **Fix Runtime & DI Blockers:** Delete duplicate `Controllers/Guide/GuidesController.cs`; register missing repositories, `IPasswordHasher`, `ITokenService`, and `JwtOptions` in `InfrastructureServiceExtensions`; register `Worker` in `Voyara.Worker/Program.cs`.
4. **Resolve EF Core Split-Brain & Unmapped Modules:** Standardize on PostgreSQL or SQL Server, add `IEntityTypeConfiguration<T>` and `DbSet<T>` for `TripAndJourney`, `AiAssistant`, `CostEstimation`, `Notifications`, and `LocalInfo`, and generate initial migrations.
5. **Fix Caching & Domain Bugs:** Fix `CachingBehavior` + `Result<T>` serialization, `Journey.MoveItem` (`JourneyDayId`), and `Country.Id` equality shadowing.

---

## 13. Prioritized Action Plan

| Priority | Phase | Tasks |
|---|---|---|
| **P0 (Immediate – Blockers)** | Build & Security | Fix `BUG-01`, `BUG-02` (compile errors); fix `BUG-03` (duplicate `GuidesController`); fix `SEC-01`, `SEC-02` (unauthenticated access & IDOR in Trips/Journeys/Assistant). |
| **P1 (High – Runtime & Data)** | DI, EF Core & Worker | Fix `BUG-06` (missing DI & `JwtOptions`); fix `BUG-05` (register Outbox `Worker`); resolve `EF-01` (SQL Server vs Npgsql) & `EF-02` (missing DbSets/configurations/migrations); fix `BUG-04` (`CachingBehavior` & `Result<T>` JSON). |
| **P2 (Medium – Domain & Arch)** | DDD & Clean Arch | Fix `BUG-07` (`Journey.MoveItem`), `BUG-08` (`Country.Id`), `DDD-01`..`DDD-08` (audit setters, `User` aggregate root, state machines, mutable collections, child repos); fix `CA-01`..`CA-04`; add rate limiting (`SEC-03`). |
| **P3 (Ongoing – Quality & Tests)** | Testing & Polish | Populate `Voyara.ArchitectureTests` (NetArchTest rules); add unit & integration tests for auth, IDOR, transactions, outbox, and domain invariants; clean up `QUAL-01`..`QUAL-04`. |
