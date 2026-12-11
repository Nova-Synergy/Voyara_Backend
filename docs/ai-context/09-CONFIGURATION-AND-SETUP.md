# Configuration and Setup

## 1. Prerequisites & Runtime Requirements

- **.NET SDK:** .NET 8.0 SDK (`net8.0`)
- **Database:** PostgreSQL with PostGIS extension (required by `UseNpgsql` + `UseNetTopologySuite`, `geometry(Point,4326)`, `xmin`, `jsonb`, and `pg_advisory_xact_lock`)
- **Cache:** Redis server (used by `StackExchange.Redis` via `RedisCacheService`)
- **Optional:**
  - Ollama local server (only if switching `IAiProvider` registration from `StubAiProvider` to `OllamaAiProvider`)
  - OpenTelemetry OTLP collector (for trace export from `Voyara.Api`)

---

## 2. Configuration Files & Keys (No Values Exposed)

### `src/Voyara.Api/appsettings.json` & `appsettings.Development.json`
| Section | Keys | Bound To |
| :--- | :--- | :--- |
| `Database` | `ConnectionString` | `DatabaseOptions` (`DatabaseOptions.SectionName`) |
| `Redis` | `ConnectionString` | `RedisOptions` (`RedisOptions.SectionName`) |
| `Ai` | `MaxConcurrentRequests`, `OllamaBaseUrl`, `Model`, `TimeoutSeconds` | `AiOptions` (`AiOptions.SectionName`) |
| `FileStorage` | `RootPath` | `FileStorageOptions` (`FileStorageOptions.SectionName`) |
| `Jwt` | `Issuer`, `Audience`, `SigningKey`, `ExpirationMinutes`, `RefreshTokenExpirationDays` | `JwtOptions` (`JwtOptions.SectionName`) |
| `Serilog` | `MinimumLevel:Default`, `MinimumLevel:Override:Microsoft`, `MinimumLevel:Override:System` | Serilog configuration |
| `AllowedHosts` | `AllowedHosts` | ASP.NET Core host filtering |

### `src/Voyara.Worker/appsettings.json` & `appsettings.Development.json`
- `Logging`: `LogLevel:Default`, `LogLevel:Microsoft.Hosting.Lifetime`

### Environment Variables Referenced
- `ASPNETCORE_ENVIRONMENT` (API `launchSettings.json`, defaults to `Development`)
- `DOTNET_ENVIRONMENT` (Worker `launchSettings.json`, defaults to `Development`)
- `Jwt__SigningKey` (referenced in `ApiServiceExtensions.cs` startup validation message; must meet `JwtOptions.MinSigningKeyLength` UTF-8 byte length)

---

## 3. Local Launch Profiles

- **`Voyara.Api` (`Properties/launchSettings.json`):**
  - `http`: `http://localhost:5010` (launches `swagger`)
  - `https`: `https://localhost:7217;http://localhost:5010` (launches `swagger`)
  - `IIS Express`: `http://localhost:61777` / SSL `44342`
- **`Voyara.Worker` (`Properties/launchSettings.json`):**
  - `TravelBridge.Worker` (`DOTNET_ENVIRONMENT=Development`)

---

## 4. Running the Solution

1. Ensure PostgreSQL (with PostGIS) and Redis are running and configure `Database:ConnectionString` and `Redis:ConnectionString`. Supply `Jwt:SigningKey` via .NET user secrets or the `Jwt__SigningKey` environment variable; never commit a signing key.
2. Note that no EF Core migrations exist in `src/`; schema creation/provisioning must be handled externally or migrations added before running against an empty database.
3. Build and run the API:
   ```bash
   dotnet build Voyara.sln
   dotnet run --project src/Voyara.Api
   ```
4. Optionally run the background worker:
   ```bash
   dotnet run --project src/Voyara.Worker
   ```
5. Swagger UI is available at `/swagger` in `Development`, SignalR chat hub at `/hubs/chat`, and health check at `/health`.
