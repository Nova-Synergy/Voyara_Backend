# AI Quick Context — Voyara Backend

> **First-stop technical reference for AI agents working in `Voyara_Backend`.**

## 1. What the Project Does
**Voyara** is a .NET 8 travel platform backend supporting destination discovery, trip & itinerary planning, cost estimation, tour guide onboarding/booking/real-time chat, AI travel assistant conversations, community reviews/suggestions, local rules, and moderation.

## 2. Tech Stack
- **.NET 8 (`net8.0`)**, C# (`Nullable` & `ImplicitUsings` enabled in `Directory.Build.props`)
- **ASP.NET Core 8** (Web API + SignalR `/hubs/chat` + Swagger + OpenTelemetry + Serilog)
- **MediatR 12.5.0** (CQRS + 5 pipeline behaviors), **FluentValidation 11.11.0**, **Mapster 7.4.0**
- **EF Core 8.0.11** configured for **PostgreSQL + PostGIS** (`UseNpgsql` + `UseNetTopologySuite` in `InfrastructureServiceExtensions.cs`, using `xmin`, `geometry(Point,4326)`, `jsonb`, `pg_advisory_xact_lock`) — *note: `.csproj` currently references `SqlServer` packages*
- **Redis** (`StackExchange.Redis` `2.8.16`) for tag-aware query caching
- **JWT Bearer** (`System.IdentityModel.Tokens.Jwt` `7.1.2`) + ASP.NET Core Identity `PasswordHasher<User>`
- **Testing:** xUnit `2.9.2`, `NetArchTest.Rules` `1.3.2`

## 3. Architecture & Request Pipeline
Clean Architecture + DDD + CQRS:
- `Voyara.SharedKernel` -> zero dependencies (`BaseEntity`, `AuditableEntity`, `AggregateRoot`, `Result`/`Result<T>`, `Error`, `Guard`, `ValueObject`)
- `Voyara.Domain` -> depends on `SharedKernel` (58 entities/child types, 24 enums, value objects, domain events, repository interfaces)
- `Voyara.Application` -> depends on `Domain` + `SharedKernel` (MediatR handlers, validators, Mapster, abstractions)
- `Voyara.Infrastructure` -> depends on `Application`, `Domain`, `SharedKernel` (`VoyaraDbContext`, EF configs, repositories, interceptors, outbox, Redis, adapters)
- `Voyara.Api` & `Voyara.Worker` -> depend on `Application` + `Infrastructure`

**MediatR Pipeline Order** (`ApplicationServiceExtensions.cs`):
`LoggingBehavior` -> `AuthorizationBehavior` (`[AuthorizeRequest]`) -> `ValidationBehavior` (FluentValidation) -> `CachingBehavior` (`ICachedQuery`) -> `TransactionBehavior` (`IBaseCommand` -> `IUnitOfWork`) -> `Handler`.

## 4. Key File Locations
| Concern | Path |
| :--- | :--- |
| Solution & Build Props | `Voyara.sln`, `Directory.Build.props` |
| API Entry & DI | `src/Voyara.Api/Program.cs`, `src/Voyara.Api/DependencyInjection/ApiServiceExtensions.cs` |
| Base Controller & Errors | `src/Voyara.Api/Controllers/BaseApiController.cs`, `src/Voyara.Api/Middleware/ExceptionHandlingMiddleware.cs` |
| SignalR Hub | `src/Voyara.Api/Hubs/ChatHub.cs` (`/hubs/chat`) |
| Worker Entry & Jobs | `src/Voyara.Worker/Program.cs`, `GuideRequestExpirationWorker.cs`, `Worker.cs` |
| App DI & Behaviors | `src/Voyara.Application/DependencyInjection/ApplicationServiceExtensions.cs`, `src/Voyara.Application/Behaviors/` |
| Infra DI & DbContext | `src/Voyara.Infrastructure/DependencyInjection/InfrastructureServiceExtensions.cs`, `src/Voyara.Infrastructure/Persistence/VoyaraDbContext.cs` |
| Interceptors & Outbox | `src/Voyara.Infrastructure/Persistence/Interceptors/` (`AuditInterceptor`, `OutboxInterceptor`), `Persistence/Outbox/OutboxProcessor.cs` |

## 5. Database & Persistence Facts
- **No EF Core migrations** exist in the repository (`src/` has no `Migrations/` folder).
- **Soft-delete & Auditing:** Handled automatically by `AuditInterceptor` on `AuditableEntity` + global query filters `!IsDeleted` in EF configurations.
- **Seeded via `HasData`:** `Roles` (`Tourist`, `TourGuide`, `Admin`) and `TransportTypes` (6 types).
- **Important Gap:** `Trip`, `Journey`, `Conversation`, `CostEstimate`, `LocalInfo`, and `Notifications` entities do not yet have EF Core `IEntityTypeConfiguration<T>` classes; 11 implemented repositories are not registered in `InfrastructureServiceExtensions.cs`.

## 6. Coding Conventions & Patterns to Respect
- **Result Pattern:** Handlers return `Result` or `Result<T>` (using `Error.Validation`, `NotFound`, `Unauthenticated`, `Unauthorized`, `Conflict`, `Failure`), never throwing exceptions for business failures.
- **Commands vs Queries:** Commands implement `ICommand` / `ICommand<T>` (inherits `IBaseCommand`, triggering `TransactionBehavior`). Queries implement `IQuery<T>` or `ICachedQuery<T>`.
- **Authorization:** Both controller `[Authorize(Policy = ...)]` (`AdminOnly`, `TouristOnly`, `GuideOnly`, `Authenticated`) and MediatR `[AuthorizeRequest(Roles = ...)]` are used.
- **Stubs currently wired in DI:** `StubAiProvider` (instead of `OllamaAiProvider`), `StubExchangeRateProvider`, `LocalFileStorage`, `InAppNotificationChannel` / `EmailNotificationChannel`, `PopularityRecommendationStrategy`.
- **Known Repo Quirks:** Duplicate `GuidesController` in `Controllers/Guide/` and `Controllers/Guides/`; `Worker.cs` (outbox polling) is not registered in `Voyara.Worker/Program.cs`.

## 7. Running the Project
- Requires **PostgreSQL + PostGIS** and **Redis**, plus `Jwt:SigningKey` (or `Jwt__SigningKey` env var meeting `JwtOptions.MinSigningKeyLength`).
- Build: `dotnet build Voyara.sln`
- Run API: `dotnet run --project src/Voyara.Api` (Swagger at `/swagger` in Development; `/health` for health check)
- Run Worker: `dotnet run --project src/Voyara.Worker`
