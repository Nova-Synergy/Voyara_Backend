# Architecture Documentation

## 1. Architecture Style

Voyara implements **Clean Architecture** combined with **Domain-Driven Design (DDD)** tactical patterns and **CQRS (Command Query Responsibility Segregation)** via **MediatR**.

- **Dependency Inversion:** `Voyara.Domain` and `Voyara.SharedKernel` sit at the core with no infrastructure dependencies. `Voyara.Application` defines abstractions (`IUnitOfWork`, `IAiProvider`, `ICacheService`, `IFileStorage`, `ICurrentUser`, etc.) implemented by `Voyara.Infrastructure`.
- **Presentation Hosts:** `Voyara.Api` and `Voyara.Worker` are thin composition roots that wire Application and Infrastructure services and dispatch work through MediatR (`ISender`).

---

## 2. Project Dependency Diagram

```mermaid
flowchart TD
    Api["Voyara.Api (Web API + SignalR)"]
    Worker["Voyara.Worker (Background Host)"]
    App["Voyara.Application (CQRS + Behaviors)"]
    Infra["Voyara.Infrastructure (EF Core, Redis, Adapters)"]
    Domain["Voyara.Domain (Entities, VOs, Repo Interfaces)"]
    Shared["Voyara.SharedKernel (BaseEntity, Result, Guard)"]

    Api --> App
    Api --> Infra
    Worker --> App
    Worker --> Infra
    Infra --> App
    Infra --> Domain
    Infra --> Shared
    App --> Domain
    App --> Shared
    Domain --> Shared
```

---

## 3. Layer Responsibilities

| Layer | Project | Responsibilities |
| :--- | :--- | :--- |
| **Shared Kernel** | `Voyara.SharedKernel` | Base entity equality (`BaseEntity`), audit metadata (`AuditableEntity`), domain event collection (`AggregateRoot`, `IDomainEvent`), railway-oriented `Result`/`Result<T>` & `Error`, `Guard`, `ValueObject` |
| **Domain** | `Voyara.Domain` | Aggregate roots, child entities, value objects, enums, domain events, static `Error` catalogs, repository interfaces |
| **Application** | `Voyara.Application` | Commands, queries, handlers, FluentValidation validators, Mapster mappings, MediatR pipeline behaviors, application-level service interfaces & domain-orchestration services (e.g., cost estimators, `JourneyConstraintValidator`, `AiContextService`) |
| **Infrastructure** | `Voyara.Infrastructure` | `VoyaraDbContext`, EF Core configurations, `AuditInterceptor`, `OutboxInterceptor`, `OutboxProcessor`, EF Core repositories, Redis cache, JWT/password hashing, local file storage, AI/exchange-rate/notification adapters |
| **Presentation / Host** | `Voyara.Api` & `Voyara.Worker` | HTTP controllers, request contracts, SignalR `ChatHub`, JWT Bearer & policy auth, `ExceptionHandlingMiddleware`, OpenTelemetry/Serilog, hosted background workers |

---

## 4. Implemented Design Patterns

1. **CQRS with MediatR:**
   - Commands implement `ICommand` (`IRequest<Result>`) or `ICommand<TResponse>` (`IRequest<Result<TResponse>>`), both inheriting `IBaseCommand`.
   - Queries implement `IQuery<TResponse>` (`IRequest<Result<TResponse>>`) or `ICachedQuery<TResponse>`.
2. **MediatR Pipeline Behaviors (Cross-Cutting Concerns):**
   Executed in registration order in `ApplicationServiceExtensions.AddApplication`:
   1. `LoggingBehavior<,>` — Logs request start, success, or failure (`Error.Code`).
   2. `AuthorizationBehavior<,>` — Reads `[AuthorizeRequest(Roles = ...)]` via reflection and checks `ICurrentUser`.
   3. `ValidationBehavior<,>` — Runs all `IValidator<TRequest>` instances in parallel and returns `Error.Validation` on failure.
   4. `CachingBehavior<,>` — Handles `ICachedQuery<TResponse>` via `ICacheService` (Redis) with tag support.
   5. `TransactionBehavior<,>` — Wraps `IBaseCommand` handlers in `IUnitOfWork` transactions (`BeginTransactionAsync` / `CommitTransactionAsync` / `RollbackTransactionAsync`).
3. **Result Pattern (No Exceptions for Control Flow):**
   - Domain and Application operations return `Result` or `Result<TValue>` with typed `Error` (`Validation`, `NotFound`, `Unauthenticated`, `Unauthorized`, `Conflict`, `Failure`).
   - `BaseApiController.HandleResult` maps `ErrorType` to HTTP status codes (`400`, `404`, `401`, `403`, `409`, `500`) using `ProblemDetails`.
4. **Repository & Unit of Work:**
   - Domain defines repository interfaces (`I*Repository`); Infrastructure implements them over `VoyaraDbContext`.
   - `UnitOfWork` coordinates `SaveChangesAsync` and explicit EF Core transactions.
5. **Transactional Outbox & Domain Events:**
   - Aggregates call `RaiseDomainEvent(IDomainEvent)`.
   - `OutboxInterceptor` captures domain events during `SaveChangesAsync`, serializes them to `outbox_messages`, and clears them from aggregates.
   - `OutboxProcessor` publishes deserialized events wrapped in `DomainEventNotification<TEvent>` via MediatR `IPublisher`.
6. **Soft-Delete & Audit Interception:**
   - `AuditInterceptor` populates `CreatedAt`/`CreatedBy`/`UpdatedAt`/`UpdatedBy` and converts `EntityState.Deleted` on `AuditableEntity` into soft-deletes (`IsDeleted = true`).
7. **Decorator Pattern:**
   - `IAiProvider`: `UsageLoggingAiProvider` wraps `RateLimitedAiProvider` which wraps `StubAiProvider`.
   - `IExchangeRateProvider`: `CachedExchangeRateProvider` wraps `StubExchangeRateProvider`.
8. **Strategy Pattern:**
   - `IRecommendationStrategy` implemented by `PopularityRecommendationStrategy`.

---

## 5. MediatR Request Pipeline Diagram

```mermaid
flowchart LR
    Controller["API Controller / ChatHub / Worker"] --> Sender["MediatR ISender"]
    Sender --> Log["1. LoggingBehavior"]
    Log --> Auth["2. AuthorizationBehavior"]
    Auth --> Val["3. ValidationBehavior"]
    Val --> Cache["4. CachingBehavior (ICachedQuery)"]
    Cache --> Tx["5. TransactionBehavior (IBaseCommand)"]
    Tx --> Handler["Command / Query Handler"]
    Handler --> Repo["Repositories / Services / UoW"]
```

---

## 6. Dependency Injection Structure

- **`AddApplication()`** (`src/Voyara.Application/DependencyInjection/ApplicationServiceExtensions.cs`):
  - MediatR + 5 open-generic pipeline behaviors
  - FluentValidation assembly scan
  - Mapster `TypeAdapterConfig.GlobalSettings` assembly scan
  - Scoped services: `IJourneyConstraintValidator`, `ITransportationCostEstimator`, `IAccommodationCostEstimator`, `IActivitiesCostEstimator`, `IAiContextService`
- **`AddInfrastructure(IConfiguration)`** (`src/Voyara.Infrastructure/DependencyInjection/InfrastructureServiceExtensions.cs`):
  - Options: `DatabaseOptions`, `RedisOptions`, `FileStorageOptions`, `AiOptions`
  - `AuditInterceptor`, `OutboxInterceptor`, `VoyaraDbContext` (`UseNpgsql` + `UseNetTopologySuite`), `UnitOfWork`
  - 15 explicitly registered repositories (note: several other repository classes in Infrastructure are not registered in `InfrastructureServiceExtensions.cs`)
  - `ICurrentUser`, `IDateTime`, `IGuideRoleGranter`, `ICacheService` (Redis), `IFileStorage`, decorated `IAiProvider`, decorated `IExchangeRateProvider`, `INotificationChannel` (InApp & Email), `IRecommendationStrategy`, `IOutboxProcessor`
- **`AddApiServices(IConfiguration)`** (`src/Voyara.Api/DependencyInjection/ApiServiceExtensions.cs`):
  - Controllers, `JwtOptions` validation & `JwtBearer` authentication, Authorization policies, SignalR, HealthChecks, Swagger/OpenAPI, OpenTelemetry tracing
