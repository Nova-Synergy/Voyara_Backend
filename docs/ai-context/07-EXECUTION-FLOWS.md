# Execution Flows

## 1. Application Startup Flow (`Voyara.Api`)

1. **Host & Logging:** `Voyara.Api/Program.cs` configures Serilog from `IConfiguration` (`Serilog` section), enriching with `LogContext` and writing to console.
2. **DI Registration:**
   - `AddApplication()`: Registers MediatR, 5 pipeline behaviors, FluentValidation validators, Mapster, and scoped domain/application services.
   - `AddInfrastructure(configuration)`: Binds `Database`, `Redis`, `FileStorage`, `Ai` options; registers `AuditInterceptor` & `OutboxInterceptor`; configures `VoyaraDbContext` (`UseNpgsql` + `UseNetTopologySuite`); registers repositories, Redis `IConnectionMultiplexer`, `LocalFileStorage`, decorated `IAiProvider` (`StubAiProvider`), decorated `IExchangeRateProvider` (`StubExchangeRateProvider`), notification channel stubs, `PopularityRecommendationStrategy`, and `OutboxProcessor`.
   - `AddApiServices(configuration)`: Registers controllers, validates `JwtOptions.SigningKey` length (throws `InvalidOperationException` if `< MinSigningKeyLength`), configures `JwtBearer` (including `/hubs/chat` query token extraction), registers authorization policies, SignalR, HealthChecks, Swagger, and OpenTelemetry tracing.
3. **HTTP Middleware Pipeline:**
   - `ExceptionHandlingMiddleware` -> `UseSerilogRequestLogging()` -> (Development: `UseSwagger()` + `UseSwaggerUI()`) -> `UseHttpsRedirection()` -> `UseAuthentication()` -> `UseAuthorization()` -> `MapControllers()` -> `MapHub<ChatHub>("/hubs/chat")` -> `MapHealthChecks("/health")`.

---

## 2. Standard HTTP Command / Query Execution Flow

```mermaid
sequenceDiagram
    participant Client
    participant Api as Controller (BaseApiController)
    participant MediatR as ISender / Pipeline
    participant Auth as AuthorizationBehavior
    participant Val as ValidationBehavior
    participant Tx as TransactionBehavior
    participant Handler as RequestHandler
    participant DB as VoyaraDbContext + Interceptors

    Client->>Api: HTTP Request (JWT Bearer)
    Api->>MediatR: Send(Command or Query)
    MediatR->>Auth: Check [AuthorizeRequest] & ICurrentUser
    Auth->>Val: Run FluentValidation validators
    Val->>Tx: BeginTransactionAsync (if IBaseCommand)
    Tx->>Handler: Handle(request)
    Handler->>DB: Repository operations + SaveChangesAsync()
    DB->>DB: AuditInterceptor + OutboxInterceptor
    Handler-->>Tx: Result / Result<T>
    Tx->>DB: CommitTransactionAsync (or Rollback on failure)
    Tx-->>Api: Result / Result<T>
    Api-->>Client: 200/201/204 or ProblemDetails
```

---

## 3. Guide Request Booking & Real-Time Chat Flow

```mermaid
sequenceDiagram
    participant Tourist
    participant Guide
    participant API as GuideRequestsController / ChatHub
    participant Handler as CommandHandler
    participant DB as VoyaraDbContext (PostgreSQL)

    Tourist->>API: POST /api/v1/guide-requests
    API->>Handler: CreateGuideRequestCommand
    Handler->>DB: pg_advisory_xact_lock(guideProfileId)
    Handler->>DB: Check taken slots & active duplicates -> Insert Pending GuideRequest
    Guide->>API: PUT /api/v1/guide-requests/{id}/accept
    API->>Handler: AcceptGuideRequestCommand
    Handler->>DB: GuideRequest.Accept() -> Creates GuideSession + ChatThread
    Tourist->>API: SignalR JoinThread(threadId) / POST /api/v1/chat-threads/{id}/messages
    API->>Handler: SendChatMessageCommand
    Handler->>DB: Persist ChatMessage
    API-->>Tourist: SignalR ReceiveMessage broadcast
    API-->>Guide: SignalR ReceiveMessage broadcast
```

---

## 4. Background Worker Flow (`Voyara.Worker`)

- **`GuideRequestExpirationWorker`** (registered in `Voyara.Worker/Program.cs`):
  - Runs on a `PeriodicTimer` every **1 minute**.
  - Opens a DI scope per batch and dispatches `ExpireOverdueGuideRequestsCommand` via `ISender` until fewer than `GuideRequestPolicy.ExpirationBatchSize` requests are expired.
- **`Worker` (`Worker.cs`)** (not registered in `Program.cs`):
  - Designed to poll `IOutboxProcessor.ProcessPendingAsync(20)` every **5 seconds** to dispatch `OutboxMessage` domain events via MediatR `IPublisher`.
