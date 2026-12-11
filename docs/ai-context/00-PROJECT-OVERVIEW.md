# Voyara Backend — Project Overview

## 1. Project Purpose

**Voyara** (also referenced in older launch/design artifacts as *Travel Bridge*) is a .NET 8 backend platform for travel discovery, trip & itinerary planning, tour guide booking and real-time chat, AI-assisted travel recommendations, cost estimation, community contributions, local cultural rules, and content moderation.

The solution (`Voyara.sln`) is structured around Clean Architecture, Domain-Driven Design (DDD), and CQRS using MediatR, exposing:
- A RESTful Web API + SignalR real-time chat host (`Voyara.Api`)
- A background worker host (`Voyara.Worker`) for scheduled tasks such as expiring overdue guide requests

---

## 2. Solution Overview

| Project | Kind | Target | Purpose |
| :--- | :--- | :--- | :--- |
| `Voyara.SharedKernel` | Class Library | `net8.0` | Base entity/aggregate/value-object primitives, `Result`/`Error` pattern, `Guard`, `IDomainEvent` |
| `Voyara.Domain` | Class Library | `net8.0` | Domain entities, aggregates, value objects, enums, domain events, error catalogs, repository interfaces |
| `Voyara.Application` | Class Library | `net8.0` | CQRS commands/queries, MediatR handlers, FluentValidation validators, Mapster configs, pipeline behaviors, service abstractions |
| `Voyara.Infrastructure` | Class Library | `net8.0` | EF Core `VoyaraDbContext`, entity configurations, repositories, interceptors, transactional outbox, Redis cache, JWT/Identity, AI/currency/storage/notification adapters |
| `Voyara.Api` | Web API | `net8.0` | ASP.NET Core Web API controllers, request contracts, authorization policies, SignalR `ChatHub`, exception middleware, OpenTelemetry, Swagger |
| `Voyara.Worker` | Worker Service | `net8.0` | .NET Generic Host background services (`GuideRequestExpirationWorker`, unregistered outbox `Worker`) |
| `Voyara.Application.UnitTests` | xUnit Test Project | `net8.0` | Unit tests for Geography, Catalog handlers, and Domain identity |
| `Voyara.ArchitectureTests` | xUnit + NetArchTest | `net8.0` | Architecture test project scaffold (currently contains no `.cs` test files) |

---

## 3. Core Capabilities & Implementation Status

| Capability / Module | Status | Notes |
| :--- | :--- | :--- |
| **Identity & Tourist Profile** | **Implemented** | JWT + refresh token auth, registration, login/logout, tourist profile, interests, preferences, profile photo upload/download/delete |
| **Geography & Localization** | **Implemented** | Countries, Cities, Languages, Destination Translations (Admin CRUD + queries) |
| **Catalog (Destinations & Categories)** | **Implemented** | Categories, Destinations (Draft/Published/Archived), geo-coordinates, images, opening hours/exceptions, ticket prices, search |
| **Trips & Sharing** | **Implemented** | Trip CRUD, itinerary attachment, token-based sharing & revocation, public/shared trip lookup |
| **Journey Planning & Cost Estimation** | **Implemented** | Journey generation, item add/move/remove, customization, constraint validation, transportation/accommodation/activities cost estimation, currency conversion |
| **Tour Guides, Requests, Sessions & Chat** | **Implemented** | Guide profiles, admin approval/rejection/suspension, guide search, booking requests (accept/reject/cancel/complete/expire), guide sessions, reviews, SignalR + REST chat threads |
| **Community** | **Implemented** | Destination reviews, favorites, place suggestions (with domain events) |
| **Moderation & Audit** | **Implemented** | Reports (submit, investigate, resolve, record outcome, dismiss), append-only audit logs, moderation domain event handlers |
| **Transportation** | **Implemented** | City transport types & city transport routes/stations/destination links |
| **AI Travel Assistant** | **Implemented (Stub AI)** | Conversations, messages, requirements tracking, context building; `StubAiProvider` is wired in DI (`OllamaAiProvider` exists but is not registered) |
| **Recommendations** | **Partially Implemented** | Queries & feedback command exist; `PopularityRecommendationStrategy` currently returns an empty list |
| **Culture & Rules** | **Partially Implemented** | `LocalRule` entity, configuration, and `ILocalRuleRepository` exist; no dedicated API controller or Application handlers |
| **Local Info** | **Partially Implemented** | Domain entities (`AwarenessArticle`, `EmbassyContact`, `SafetyGuide`) exist; Application/Infrastructure/API layers are empty |
| **Notifications** | **Partially Implemented** | Domain entities/enums exist; `InAppNotificationChannel` & `EmailNotificationChannel` are logger stubs; no Application handlers/controllers |
| **Outbox Event Processing** | **Partially Implemented** | `OutboxInterceptor` & `OutboxProcessor` are implemented; `Worker.cs` (outbox polling worker) is not registered in `Voyara.Worker/Program.cs` |
| **Administration / Currency / Search** | **Placeholder / Stubbed** | Empty `.gitkeep` folders in Application/Domain/Infrastructure; `StubExchangeRateProvider` has 4 hardcoded currency pairs |

---

## 4. High-Level Technology Stack

- **Runtime & Language:** .NET 8 (`net8.0`), C# with `Nullable` and `ImplicitUsings` enabled
- **API & Real-Time:** ASP.NET Core 8, SignalR, Swashbuckle (Swagger/OpenAPI)
- **CQRS & Validation:** MediatR `12.5.0`, FluentValidation `11.11.0`, Mapster `7.4.0`
- **Persistence & Spatial:** Entity Framework Core `8.0.11`, PostgreSQL (`UseNpgsql` + `NetTopologySuite` in `InfrastructureServiceExtensions`; note `.csproj` package mismatch with `SqlServer` packages—see `03-TECHNOLOGIES-AND-DEPENDENCIES.md`)
- **Caching:** Redis via `StackExchange.Redis` `2.8.16`
- **Auth & Security:** ASP.NET Core JWT Bearer (`8.0.11`), `System.IdentityModel.Tokens.Jwt` (`7.1.2`), ASP.NET Core Identity `PasswordHasher<User>`
- **Observability:** Serilog (`Serilog.AspNetCore`, `Serilog.Extensions.Hosting`), OpenTelemetry (`AspNetCore`, `Http`, `OTLP` exporter)
- **Testing:** xUnit `2.9.2`, NetArchTest.Rules `1.3.2`
