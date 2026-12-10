# Technologies and Dependencies

## 1. Runtime & Build System

- **Target Framework:** `.NET 8.0` (`net8.0`) across all 8 projects in `Voyara.sln`
- **Build Configuration:** `Directory.Build.props` at solution root enables:
  - `<Nullable>enable</Nullable>`
  - `<ImplicitUsings>enable</ImplicitUsings>`
  - `<GenerateDocumentationFile>true</GenerateDocumentationFile>`
  - `<NoWarn>$(NoWarn);CS1591</NoWarn>`

---

## 2. Packages by Project

### `Voyara.SharedKernel` & `Voyara.Domain`
- **External NuGet Packages:** None (pure .NET 8 BCL)

### `Voyara.Application`
| Package | Version | Role |
| :--- | :--- | :--- |
| `MediatR` | `12.5.0` | CQRS request/handler dispatch, pipeline behaviors, domain event notifications |
| `FluentValidation.DependencyInjectionExtensions` | `11.11.0` | Declarative request validation in `ValidationBehavior` |
| `Mapster` | `7.4.0` | Object-to-object DTO mapping |
| `Mapster.DependencyInjection` | `1.0.1` | Registers `IMapper` / `TypeAdapterConfig` in DI |
| `Microsoft.Extensions.Logging.Abstractions` | `8.0.2` | Structured logging in behaviors and services |

### `Voyara.Infrastructure`
| Package | Version | Role |
| :--- | :--- | :--- |
| `Microsoft.EntityFrameworkCore` | `8.0.11` | ORM, `DbContext`, change tracking, interceptors |
| `Microsoft.EntityFrameworkCore.SqlServer` | `8.0.11` | Referenced in `.csproj` *(see provider note below)* |
| `Microsoft.EntityFrameworkCore.SqlServer.NetTopologySuite` | `8.0.11` | Referenced in `.csproj` *(see provider note below)* |
| `StackExchange.Redis` | `2.8.16` | Distributed caching & tag-set invalidation (`RedisCacheService`) |
| `System.IdentityModel.Tokens.Jwt` | `7.1.2` | JWT creation & HMAC-SHA256 signing (`JwtTokenService`) |
| `Microsoft.Extensions.Options.ConfigurationExtensions` | `8.0.0` | Binding `DatabaseOptions`, `RedisOptions`, `FileStorageOptions`, `AiOptions` |
| FrameworkReference `Microsoft.AspNetCore.App` | SDK | Access to `IHttpContextAccessor` and ASP.NET Core Identity `PasswordHasher<T>` |

> [!NOTE]
> **Observed EF Core Provider Configuration:** `Voyara.Infrastructure.csproj` references `Microsoft.EntityFrameworkCore.SqlServer` and `Microsoft.EntityFrameworkCore.SqlServer.NetTopologySuite` (`8.0.11`), whereas `InfrastructureServiceExtensions.cs` calls `options.UseNpgsql(..., npgsql => npgsql.UseNetTopologySuite())`, entity configurations use PostgreSQL features (`xmin`, `geometry(Point,4326)`, `jsonb`, `"\"IsDeleted\" = false"`), and `GuideRequestRepository.AcquireGuideLockAsync` uses PostgreSQL `pg_advisory_xact_lock`.

### `Voyara.Api`
| Package | Version | Role |
| :--- | :--- | :--- |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | `8.0.11` | JWT Bearer token authentication (HTTP + SignalR query string) |
| `Swashbuckle.AspNetCore` | `6.9.0` | Swagger/OpenAPI generation & UI in Development |
| `Serilog.AspNetCore` | `8.0.3` | Structured logging & HTTP request logging |
| `OpenTelemetry.Extensions.Hosting` | `1.11.2` | OpenTelemetry tracing host integration |
| `OpenTelemetry.Instrumentation.AspNetCore` | `1.12.0` | Automatic ASP.NET Core request tracing |
| `OpenTelemetry.Instrumentation.Http` | `1.12.0` | Outgoing `HttpClient` tracing |
| `OpenTelemetry.Exporter.OpenTelemetryProtocol` | *(referenced in `Program` / `ApiServiceExtensions`)* | OTLP trace export (note: `Voyara.Api.csproj` on `master` lists `Extensions.Hosting`, `Instrumentation.AspNetCore`, `Instrumentation.Http`) |

### `Voyara.Worker`
| Package | Version | Role |
| :--- | :--- | :--- |
| `Microsoft.Extensions.Hosting` | `8.0.1` | Generic Host for `BackgroundService` workers |
| `Serilog.Extensions.Hosting` | `8.0.0` | Serilog integration for Generic Host |
| `Serilog.Sinks.Console` | `6.0.0` | Console log output |

### Test Projects
- **`Voyara.Application.UnitTests`:** `Microsoft.NET.Test.Sdk` (`17.12.0`), `xunit` (`2.9.2`), `xunit.runner.visualstudio` (`2.8.2`)
- **`Voyara.ArchitectureTests`:** `Microsoft.NET.Test.Sdk` (`17.12.0`), `NetArchTest.Rules` (`1.3.2`), `xunit` (`2.9.2`), `xunit.runner.visualstudio` (`2.8.2`)

---

## 3. External Services & Infrastructure Dependencies

| Service | Integration / Adapter | Status |
| :--- | :--- | :--- |
| **PostgreSQL + PostGIS** | `VoyaraDbContext` (`UseNpgsql` + `UseNetTopologySuite`) | Configured in `InfrastructureServiceExtensions` & entity configs; no EF migrations exist in repo |
| **Redis** | `StackExchange.Redis` via `RedisCacheService` | Implemented & registered |
| **Ollama (Local LLM)** | `OllamaAiProvider` (`/api/generate`) | Implemented, **not** registered in DI (`StubAiProvider` is registered instead) |
| **OpenTelemetry Collector** | OTLP exporter in `ApiServiceExtensions` | Registered in `Voyara.Api` |
| **Local File System** | `LocalFileStorage` | Implemented as a stub for object storage |
| **Exchange Rate API** | `StubExchangeRateProvider` + `CachedExchangeRateProvider` | Stubbed with 4 hardcoded pairs (`USD`/`EUR`/`GBP`) |
| **Email / Push / In-App** | `EmailNotificationChannel`, `InAppNotificationChannel` | Logger-only stubs |
