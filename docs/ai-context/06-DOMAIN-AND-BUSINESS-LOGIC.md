# Domain Model & Business Logic

## 1. Domain Primitives (`Voyara.SharedKernel`)

- **`BaseEntity`:** Provides `Guid Id` (default `Guid.NewGuid()`) and identity-based equality (`Equals`, `GetHashCode`, `==`, `!=` comparing runtime type and `Id`).
- **`AuditableEntity : BaseEntity`:** Adds `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, and `IsDeleted` (managed automatically by `AuditInterceptor`).
- **`AggregateRoot : AuditableEntity`:** Adds `DomainEvents` (`IReadOnlyCollection<IDomainEvent>`), `RaiseDomainEvent(IDomainEvent)`, and `ClearDomainEvents()`.
- **`ValueObject`:** Structural equality via `GetEqualityComponents()`.
- **`Result` / `Result<TValue>` & `Error`:** Encapsulates success/failure outcomes with `ErrorType` (`Validation`, `NotFound`, `Unauthenticated`, `Unauthorized`, `Conflict`, `Failure`).
- **`Guard`:** Validation helpers (`AgainstNull`, `AgainstNullOrWhiteSpace`, `AgainstOutOfRange`) returning `Result<T>`.

---

## 2. Value Objects (`Voyara.Domain.ValueObjects` & Subdomains)

| Value Object | Location | Properties & Invariants |
| :--- | :--- | :--- |
| `GeoPoint` | `ValueObjects/GeoPoint.cs` | `Latitude` (-90..90), `Longitude` (-180..180) |
| `Money` | `ValueObjects/Money.cs` | `Amount` (>= 0), 3-char `Currency`; supports `Add(Money)` with currency match |
| `CostRange` | `ValueObjects/CostRange.cs` | `Money Minimum`, `Money Maximum` |
| `LanguageCode` | `ValueObjects/LanguageCode.cs` | Normalized language code (`Primary`, `English`) |
| `PhotoUrl` | `ValueObjects/PhotoUrl.cs` | Max 2048 chars; http/https URL or plain storage key |
| `Rating` | `ValueObjects/Rating.cs` | Integer `1..5` |
| `AuditDetails` | `ValueObjects/AuditDetails.cs` | JSON object string (max 8000, default `"{}"`) |
| `ReportTarget` | `ValueObjects/ReportTarget.cs` | `(ReportTargetType Type, Guid Id)`; `Allows(ModerationAction)` |
| `TripRequirements` | `ValueObjects/TripRequirements.cs` | `Country`, `DurationDays`, `Interests`, `BudgetAmount/Currency`, `TravelStyle`, `TransportPreference`; `IsComplete()`, `MissingFields()` |
| `NotificationMessage` / `NotificationPayload` | `ValueObjects/` | Title/Body length guards; JSON object validation |
| `RuleScope` & `LocalRuleTranslation` | `Entities/CultureandRules/` | Scope (`Country`/`City`/`Destination` + `TargetId`) and localized rule text |
| `DestinationTransport` & `StationInput` | `Entities/Transportation/` | Destination link VO and station creation record |

---

## 3. Domain Relationships Overview

```mermaid
flowchart LR
    User --> TouristProfile
    User --> GuideProfile
    User --> Trip
    User --> Conversation
    Country --> City
    City --> Destination
    City --> GuideProfile
    City --> CityTransport
    Category --> Destination
    Category --> GuideProfile
    Trip --> Journey
    Journey --> JourneyDay
    JourneyDay --> JourneyItem
    JourneyItem --> Destination
    GuideProfile --> GuideRequest
    GuideRequest --> GuideSession
    GuideRequest --> ChatThread
    GuideRequest --> GuideReview
```

---

## 4. Key Business Rules & Invariants by Subdomain

### Identity
- `User` manages roles (`Tourist`, `TourGuide`, `Admin`), password hash, and `RefreshToken` lifecycle (`IssueRefreshToken`, `FindActiveRefreshToken`, `RevokeRefreshToken`, `RevokeAllRefreshTokens`).
- `TouristProfile` has a 1:1 link to `User`, stores nationality, preferred language, `BudgetLevel` (`Economy`, `Standard`, `Premium`), photo key, `Interest` tags, and `VisitHistory` records.

### Geography & Localization
- `Country` (`int Id`, ISO code, default currency, time zone) owns `City` (`Guid Id`, coordinates, `IsActive`).
- `Language` (`string Code`, `Name`, `IsRtl`) supports `DestinationTranslation` per destination.

### Catalog
- `Destination` lifecycle: `Draft` -> `Published` (raises `DestinationPublishedDomainEvent`) -> `Archived`.
- `Destination` owns `DestinationImage` (cover image management), `OpeningHour` (per `DayOfWeek`), `OpeningException` (date overrides), `TicketPrice` (per `VisitorType`), and `DestinationTranslation`.
- `Destination.ApplyReviewStatistics(double avg, int count)` updates cached rating aggregates.

### Guides & Booking Lifecycle
- `GuideProfile` starts as `Pending`, transitions via `Approve()` (grants `TourGuide` role via `IGuideRoleGranter`), `Reject(reason)`, or `Suspend()`.
- `GuideRequest` lifecycle:
  - Created as `Pending` with `ExpiresAt` (guarded against duplicate active requests and overlapping slots using PostgreSQL `pg_advisory_xact_lock` per guide).
  - `Accept(...)` creates `GuideSession` (with `MeetingLocation`, `AgreedPrice`, `Currency`) and opens a `ChatThread`.
  - `Reject(reason)`, `Cancel()`, `Expire(now)` (triggered by `GuideRequestExpirationWorker`), or `Complete()`.
  - `AddReview(rating, text)` creates `GuideReview` and updates `GuideProfile.ApplyReview(rating)`.

### Trips, Journeys & Cost Estimation
- `Trip` tracks date range (`StartDate`, `EndDate`), `TripStatus`, `Visibility` (`Private`, `Shared`, `Public`), optional `JourneyId`, and `TripShare` tokens (`Share`, `RevokeShare`).
- `Journey` contains ordered `JourneyDay`s and `JourneyItem`s (`AddItem`, `RemoveItem`, `MoveItem`), `Validate()`, and `CostEstimate` snapshots.
- `JourneyConstraintValidator` validates journey structure/constraints; `TransportationCostEstimator`, `AccommodationCostEstimator`, and `ActivitiesCostEstimator` calculate cost breakdowns.

### Community & Moderation (Event-Driven)
- `Review`, `PlaceSuggestion`, `Favorite`, and `Report` raise domain events (`ReviewSubmittedDomainEvent`, `PlaceSuggestionApprovedDomainEvent`, `FavoriteAddedDomainEvent`, `ReportFiledDomainEvent`, `ReportInvestigationStartedDomainEvent`, `ReportActionTakenDomainEvent`, `ReportResolvedDomainEvent`, etc.).
- `Moderation` has Application event handlers (`ReportInvestigationStartedEventHandler`, `ReportActionTakenEventHandler`, `ReportResolvedEventHandler`) that respond to outbox-dispatched `DomainEventNotification<T>` events.
