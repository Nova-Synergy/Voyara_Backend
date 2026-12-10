# API Documentation

## 1. API Conventions, Error Handling & Auth

- **Base Controller:** `BaseApiController` (`src/Voyara.Api/Controllers/BaseApiController.cs`) decorates all controllers with `[ApiController]` and exposes `HandleResult(...)`.
  - `Result.IsSuccess` -> `200 OK` (or `201 Created` / `204 NoContent` on specific actions).
  - `Result.IsFailure` -> `ProblemDetails` mapped by `ErrorType`: `Validation` -> `400`, `NotFound` -> `404`, `Unauthenticated` -> `401`, `Unauthorized` -> `403`, `Conflict` -> `409`, `Failure` -> `500`.
- **Exception Middleware:** `ExceptionHandlingMiddleware` maps `DbUpdateConcurrencyException` to `409 Conflict` (`General.ConcurrencyConflict`) and unhandled exceptions to `500 Internal Server Error` (`ProblemDetails`).
- **Authorization Policies (`AuthorizationPolicies.cs`):**
  - `Authenticated`: `RequireAuthenticatedUser()`
  - `AdminOnly`: `RequireRole(Roles.Admin)`
  - `TouristOnly`: `RequireRole(Roles.Tourist)`
  - `GuideOnly`: `RequireRole(Roles.TourGuide)`
- **Application-Level Authorization:** `AuthorizationBehavior` also enforces `[AuthorizeRequest(Roles = ...)]` on MediatR commands/queries.

> [!NOTE]
> **Duplicate Controller:** Both `Controllers/Guide/GuidesController.cs` and `Controllers/Guides/GuidesController.cs` exist and declare `[Route("api/v1/guides")]` with overlapping routes (`Guides/GuidesController.cs` additionally defines `GET {id:guid}/reviews`). Also, `Controllers/Guide/AdminGuidesController.cs` uses namespace `Voyara.Api.Controllers.Guides`.

---

## 2. Implemented Endpoints by Module

### Identity & Auth
| Controller | Route | Method | Auth | Request / Query | MediatR Request |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `AuthController` | `api/v1/auth/register` | `POST` | `[AllowAnonymous]` | `RegisterRequest` | `RegisterUserCommand` (201) |
| `AuthController` | `api/v1/auth/login` | `POST` | `[AllowAnonymous]` | `LoginRequest` | `LoginCommand` |
| `AuthController` | `api/v1/auth/refresh` | `POST` | `[AllowAnonymous]` | `RefreshTokenRequest` | `RefreshAccessTokenCommand` |
| `AuthController` | `api/v1/auth/logout` | `POST` | `[AllowAnonymous]` | `LogoutRequest` | `LogoutCommand` (204) |
| `UsersController` | `api/v1/users/me` | `GET` | `Authenticated` | — | `GetCurrentUserQuery` |
| `TouristProfileController` | `api/v1/profile` | `GET` | `TouristOnly` | — | `GetMyTouristProfileQuery` |
| `TouristProfileController` | `api/v1/profile` | `PUT` | `TouristOnly` | `UpdateTouristProfileRequest` | `UpdateMyTouristProfileCommand` |
| `TouristProfileController` | `api/v1/profile/interests` | `GET` | `TouristOnly` | — | `GetAvailableInterestsQuery` |
| `TouristProfileController` | `api/v1/profile/preferences` | `PUT` | `TouristOnly` | `UpdateTouristPreferencesRequest` | `UpdateMyPreferencesCommand` |
| `TouristProfileController` | `api/v1/profile/photo` | `GET` | `TouristOnly` | — | `GetMyProfileImageQuery` (`File`) |
| `TouristProfileController` | `api/v1/profile/photo` | `PUT` | `TouristOnly` | `IFormFile file` (max 6 MB) | `UploadMyProfileImageCommand` |
| `TouristProfileController` | `api/v1/profile/photo` | `DELETE` | `TouristOnly` | — | `RemoveMyProfileImageCommand` |

### Geography & Localization (Admin)
| Controller | Route | Method | Auth | Request / Query | MediatR Request |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `CountriesController` | `api/v1/admin/countries` | `GET` | `AdminOnly` | `isActive, search` | `GetCountriesQuery` |
| `CountriesController` | `api/v1/admin/countries/{id:int}` | `GET` | `AdminOnly` | `id` | `GetCountryByIdQuery` |
| `CountriesController` | `api/v1/admin/countries` | `POST` | `AdminOnly` | `CreateCountryCommand` | `CreateCountryCommand` |
| `CountriesController` | `api/v1/admin/countries/{id:int}` | `PUT` | `AdminOnly` | `UpdateCountryCommand` | `UpdateCountryCommand` |
| `CountriesController` | `api/v1/admin/countries/{id:int}/activate` | `PATCH` | `AdminOnly` | `id` | `ActivateCountryCommand` |
| `CountriesController` | `api/v1/admin/countries/{id:int}/deactivate` | `PATCH` | `AdminOnly` | `id` | `DeactivateCountryCommand` |
| `CitiesController` | `api/v1/admin/cities` | `GET` | `AdminOnly` | `countryId, isActive` | `GetCitiesQuery` |
| `CitiesController` | `api/v1/admin/cities/{id:int}` | `GET` | `AdminOnly` | `id` | `GetCityByIdQuery` |
| `CitiesController` | `api/v1/admin/cities` | `POST` | `AdminOnly` | `CreateCityCommand` | `CreateCityCommand` |
| `CitiesController` | `api/v1/admin/cities/{id:int}` | `PUT` | `AdminOnly` | `UpdateCityCommand` | `UpdateCityCommand` |
| `CitiesController` | `api/v1/admin/cities/{id:int}/activate` | `PATCH` | `AdminOnly` | `id` | `ActivateCityCommand` |
| `CitiesController` | `api/v1/admin/cities/{id:int}/deactivate` | `PATCH` | `AdminOnly` | `id` | `DeactivateCityCommand` |
| `LanguagesController` | `api/v1/admin/languages` | `GET` | `AdminOnly` | — | `GetAllLanguagesQuery` |
| `LanguagesController` | `api/v1/admin/languages/{code}` | `GET` | `AdminOnly` | `code` | `GetLanguageByCodeQuery` |
| `LanguagesController` | `api/v1/admin/languages` | `POST` | `AdminOnly` | `CreateLanguageCommand` | `CreateLanguageCommand` |
| `LanguagesController` | `api/v1/admin/languages/{code}` | `PUT` | `AdminOnly` | `UpdateLanguageCommand` | `UpdateLanguageCommand` |
| `LanguagesController` | `api/v1/admin/languages/{code}` | `DELETE` | `AdminOnly` | `code` | `DeleteLanguageCommand` |
| `DestinationTranslationsController` | `api/v1/admin/destinations/{destinationId:guid}/translations` | `GET` | `AdminOnly` | `destinationId` | `GetDestinationTranslationsQuery` |
| `DestinationTranslationsController` | `api/v1/admin/destinations/{destinationId:guid}/translations/{languageCode}` | `PUT` | `AdminOnly` | `SetDestinationTranslationCommand` | `SetDestinationTranslationCommand` |
| `DestinationTranslationsController` | `api/v1/admin/destinations/{destinationId:guid}/translations/{languageCode}` | `DELETE` | `AdminOnly` | `destinationId, languageCode` | `RemoveDestinationTranslationCommand` |

### Catalog (Destinations & Categories)
| Controller | Route | Method | Auth | Request / Query | MediatR Request |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `DestinationsController` | `api/v1/destinations` | `GET` | None on controller | `searchTerm, page, pageSize` | `SearchDestinationsQuery` |
| `DestinationsController` | `api/v1/destinations/{id:guid}` | `GET` | None on controller | `id` | `GetDestinationByIdQuery` |
| `DestinationsController` | `api/v1/destinations` | `POST` | None on controller | `CreateDestinationRequest` | `CreateDestinationCommand` |
| `AdminDestinationsController` | `api/v1/admin/admindestinations` | `POST` | `AdminOnly` | `CreateDestinationCommand` | `CreateDestinationCommand` |
| `AdminDestinationsController` | `api/v1/admin/admindestinations/{id:guid}` | `PUT` | `AdminOnly` | `UpdateDestinationCommand` | `UpdateDestinationCommand` |
| `AdminDestinationsController` | `api/v1/admin/admindestinations/{id:guid}/publish` | `POST` | `AdminOnly` | `id` | `PublishDestinationCommand` |
| `AdminDestinationsController` | `api/v1/admin/admindestinations/{id:guid}/archive` | `POST` | `AdminOnly` | `id` | `ArchiveDestinationCommand` |
| `CategoriesController` | `api/v1/admin/categories` | `GET` | `AdminOnly` | `isActive, search` | `GetAllCategoriesQuery` |
| `CategoriesController` | `api/v1/admin/categories/{id:guid}` | `GET` | `AdminOnly` | `id` | `GetCategoryByIdQuery` |
| `CategoriesController` | `api/v1/admin/categories` | `POST` | `AdminOnly` | `CreateCategoryCommand` | `CreateCategoryCommand` |
| `CategoriesController` | `api/v1/admin/categories/{id:guid}` | `PUT` | `AdminOnly` | `UpdateCategoryCommand` | `UpdateCategoryCommand` |
| `CategoriesController` | `api/v1/admin/categories/{id:guid}/activate` | `PATCH` | `AdminOnly` | `id` | `ActivateCategoryCommand` |
| `CategoriesController` | `api/v1/admin/categories/{id:guid}` | `DELETE` | `AdminOnly` | `id` | `DeactivateCategoryCommand` |

### Trips, Planning, Cost Estimation & Recommendations
| Controller | Route | Method | Auth | Request / Query | MediatR Request |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `TripsController` | `api/v1/trips` | `GET` | None on controller | `page, pageSize, status` | `GetMyTripsQuery` |
| `TripsController` | `api/v1/trips/{id:guid}` | `GET` | None on controller | `id` | `GetTripByIdQuery` |
| `TripsController` | `api/v1/trips` | `POST` | None on controller | `CreateTripRequest` | `CreateTripCommand` |
| `TripsController` | `api/v1/trips/{id:guid}` | `PUT` | None on controller | `UpdateTripRequest` | `UpdateTripCommand` |
| `TripsController` | `api/v1/trips/{id:guid}/share` | `POST` | None on controller | `ShareTripRequest?` | `ShareTripCommand` |
| `TripsController` | `api/v1/trips/{id:guid}/shares/{token}` | `DELETE` | None on controller | `id, token` | `RevokeTripShareCommand` |
| `TripsController` | `api/v1/trips/{id:guid}` | `DELETE` | None on controller | `id` | `DeleteTripCommand` |
| `TripsController` | `api/v1/trips/shared/{token}` | `GET` | None on controller | `token` | `GetSharedTripByTokenQuery` |
| `JourneysController` | `api/v1/journeys/{id:guid}` | `GET` | None on controller | `id` | `GetJourneyByIdQuery` |
| `JourneysController` | `api/v1/journeys/{id:guid}/validate` | `GET` | None on controller | `id` | `ValidateJourneyQuery` |
| `JourneysController` | `api/v1/journeys/generate` | `POST` | None on controller | `GenerateJourneyRequest` | `GenerateJourneyCommand` |
| `JourneysController` | `api/v1/journeys/{id:guid}/items/{itemId:guid}/move` | `PUT` | None on controller | `MoveJourneyItemRequest` | `MoveJourneyItemCommand` |
| `JourneysController` | `api/v1/journeys/{id:guid}/items` | `POST` | None on controller | `AddJourneyItemRequest` | `AddJourneyItemCommand` |
| `JourneysController` | `api/v1/journeys/{id:guid}/items/{itemId:guid}` | `DELETE` | None on controller | `id, itemId` | `RemoveJourneyItemCommand` |
| `JourneysController` | `api/v1/journeys/{id:guid}` | `PUT` | None on controller | `UpdateJourneyRequest` | `UpdateJourneyCommand` |
| `JourneysController` | `api/v1/journeys/{id:guid}/customize` | `POST` | None on controller | `CustomizeJourneyRequest` | `CustomizeJourneyCommand` |
| `JourneysController` | `api/v1/journeys/{id:guid}/cost/transportation` | `GET` | None on controller | `currency` | `EstimateTransportationCostQuery` |
| `JourneysController` | `api/v1/journeys/{id:guid}/cost/accommodation` | `GET` | None on controller | `currency, tier` | `EstimateAccommodationCostQuery` |
| `JourneysController` | `api/v1/journeys/{id:guid}/cost/activities` | `GET` | None on controller | `currency` | `EstimateActivitiesCostQuery` |
| `JourneysController` | `api/v1/journeys/{id:guid}/cost-estimate` | `POST` | None on controller | `GenerateCostEstimateRequest?` | `GenerateCostEstimateCommand` |
| `JourneysController` | `api/v1/journeys/{id:guid}/cost-breakdown` | `GET` | None on controller | `currency` | `GetJourneyCostBreakdownQuery` |
| `JourneysController` | `api/v1/journeys/{id:guid}/cost-breakdown/convert` | `GET` | None on controller | `targetCurrency` | `ConvertCostBreakdownQuery` |
| `RecommendationsController` | `api/v1/recommendations/destinations` | `GET` | None on controller | `limit, cityId, categoryId` | `GetDestinationRecommendationsQuery` |
| `RecommendationsController` | `api/v1/recommendations/journeys` | `GET` | None on controller | `limit, totalDays` | `GetJourneyRecommendationsQuery` |
| `RecommendationsController` | `api/v1/recommendations/activities` | `GET` | None on controller | `limit, cityId, categoryId` | `GetActivityRecommendationsQuery` |
| `RecommendationsController` | `api/v1/recommendations/feedback` | `POST` | None on controller | `SubmitRecommendationFeedbackRequest` | `SubmitRecommendationFeedbackCommand` |

### Guides, Requests, Sessions, Reviews & Chat
| Controller | Route | Method | Auth | Request / Query | MediatR Request |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `GuidesController` | `api/v1/guides` | `GET` | `[AllowAnonymous]` | `cityId, language, expertiseCategoryId, minRating, minPrice, maxPrice, pricingUnit, currency, page, pageSize` | `GetApprovedGuidesQuery` |
| `GuidesController` | `api/v1/guides/{id:guid}` | `GET` | `[AllowAnonymous]` | `id` | `GetGuideProfileDetailsQuery` |
| `GuidesController` *(Guides/)* | `api/v1/guides/{id:guid}/reviews` | `GET` | `[AllowAnonymous]` | `id, page, pageSize` | `GetGuideReviewsQuery` |
| `GuidesController` | `api/v1/guides/me` | `GET` | `[Authorize]` | — | `GetMyGuideProfileQuery` |
| `GuidesController` | `api/v1/guides/profile` | `POST` | `[Authorize]` | `CreateGuideProfileRequest` | `CreateGuideProfileCommand` (201) |
| `GuidesController` | `api/v1/guides/profile` | `PUT` | `[Authorize]` | `UpdateGuideProfileRequest` | `UpdateGuideProfileCommand` |
| `GuidesController` | `api/v1/guides/profile/submit` | `POST` | `[Authorize]` | — | `SubmitGuideApplicationCommand` |
| `AdminGuidesController` | `api/v1/admin/guides` | `GET` | `AdminOnly` | `status, page, pageSize` | `GetGuideApplicationsQuery` |
| `AdminGuidesController` | `api/v1/admin/guides/{id:guid}` | `GET` | `AdminOnly` | `id` | `GetGuideProfileDetailsQuery` |
| `AdminGuidesController` | `api/v1/admin/guides/{id:guid}/approve` | `POST` | `AdminOnly` | `id` | `ApproveGuideProfileCommand` |
| `AdminGuidesController` | `api/v1/admin/guides/{id:guid}/reject` | `POST` | `AdminOnly` | `RejectGuideProfileRequest` | `RejectGuideProfileCommand` |
| `AdminGuidesController` | `api/v1/admin/guides/{id:guid}/suspend` | `POST` | `AdminOnly` | `id` | `SuspendGuideProfileCommand` |
| `GuideRequestsController` | `api/v1/guide-requests` | `POST` | `[Authorize]` | `CreateGuideRequestRequest` | `CreateGuideRequestCommand` (201) |
| `GuideRequestsController` | `api/v1/guide-requests` | `GET` | `[Authorize]` | `status, page, pageSize` | `GetMyGuideRequestsQuery` |
| `GuideRequestsController` | `api/v1/guide-requests/incoming` | `GET` | `[Authorize]` | `status, page, pageSize` | `GetIncomingGuideRequestsQuery` |
| `GuideRequestsController` | `api/v1/guide-requests/{id:guid}` | `GET` | `[Authorize]` | `id` | `GetGuideRequestByIdQuery` |
| `GuideRequestsController` | `api/v1/guide-requests/{id:guid}/accept` | `PUT` | `[Authorize]` | `AcceptGuideRequestRequest` | `AcceptGuideRequestCommand` |
| `GuideRequestsController` | `api/v1/guide-requests/{id:guid}/reject` | `PUT` | `[Authorize]` | `RejectGuideRequestRequest` | `RejectGuideRequestCommand` |
| `GuideRequestsController` | `api/v1/guide-requests/{id:guid}/cancel` | `PUT` | `[Authorize]` | `id` | `CancelGuideRequestCommand` |
| `GuideRequestsController` | `api/v1/guide-requests/{id:guid}/complete` | `PUT` | `[Authorize]` | `id` | `CompleteGuideRequestCommand` |
| `GuideSessionsController` | `api/v1/guide-sessions/{id:guid}` | `GET` | `[Authorize]` | `id` | `GetGuideSessionByIdQuery` |
| `GuideReviewsController` | `api/v1/guide-reviews` | `POST` | `[Authorize]` | `CreateGuideReviewRequest` | `CreateGuideReviewCommand` (201) |
| `GuideReviewsController` | `api/v1/guide-reviews/{id:guid}` | `GET` | `[AllowAnonymous]` | `id` | `GetGuideReviewByIdQuery` |
| `ChatThreadsController` | `api/v1/chat-threads/{id:guid}/messages` | `POST` | `[Authorize]` | `SendChatMessageRequest` | `SendChatMessageCommand` (+ SignalR broadcast) |
| `ChatThreadsController` | `api/v1/chat-threads/{id:guid}/messages` | `GET` | `[Authorize]` | `page, pageSize` | `GetChatMessagesQuery` |

### AI Assistant & Transportation
| Controller | Route | Method | Auth | Request / Query | MediatR Request |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `AssistantController` | `api/v1/assistant/conversations` | `POST` | None on controller | `CreateConversationRequest?` | `CreateConversationCommand` |
| `AssistantController` | `api/v1/assistant/conversations` | `GET` | None on controller | `page, pageSize` | `GetMyConversationsQuery` |
| `AssistantController` | `api/v1/assistant/conversations/{id:guid}` | `GET` | None on controller | `id` | `GetConversationByIdQuery` |
| `AssistantController` | `api/v1/assistant/conversations/{id:guid}/context` | `GET` | None on controller | `searchHint, maxDestinations` | `GetConversationContextQuery` |
| `AssistantController` | `api/v1/assistant/conversations/{id:guid}/messages` | `POST` | None on controller | `SendMessageRequest` | `SendMessageToAssistantCommand` |
| `AssistantController` | `api/v1/assistant/conversations/{id:guid}/archive` | `POST` | None on controller | `id` | `ArchiveConversationCommand` |
| `AssistantController` | `api/v1/assistant/conversations/{id:guid}/recommendations` | `POST` | None on controller | `RequestRecommendationPromptRequest?` | `RequestTravelRecommendationsCommand` |
| `AssistantController` | `api/v1/assistant/conversations/{id:guid}/requirements` | `PUT` | None on controller | `UpdateRequirementsRequest` | `UpdateConversationRequirementsCommand` |
| `TransportationsController` | `api/v1/transportations` | `GET` | `[AllowAnonymous]` | `cityId, transportTypeId, destinationId, minCost, maxCost, currency, page, pageSize` | `GetCityTransportsQuery` |
| `TransportationsController` | `api/v1/transportations/{id:guid}` | `GET` | `[AllowAnonymous]` | `id` | `GetCityTransportByIdQuery` |
| `TransportationsController` | `api/v1/transportations` | `POST` | `AdminOnly` | `CreateCityTransportRequest` | `CreateCityTransportCommand` (201) |
| `TransportationsController` | `api/v1/transportations/{id:guid}` | `PUT` | `AdminOnly` | `UpdateCityTransportRequest` | `UpdateCityTransportCommand` (204) |
| `TransportationsController` | `api/v1/transportations/{id:guid}` | `DELETE` | `AdminOnly` | `id` | `DeleteCityTransportCommand` (204) |

---

## 3. SignalR Hub & Health Check

- **ChatHub (`/hubs/chat`):** `[Authorize]`, accepts JWT via `access_token` query parameter. Methods: `JoinThread(Guid threadId)`, `LeaveThread(Guid threadId)`, `SendMessage(Guid threadId, string text)` (dispatches `SendChatMessageCommand` and broadcasts `ReceiveMessage` to group `chat-thread:{threadId:N}`).
- **Health Check (`/health`):** Mapped via `MapHealthChecks("/health")` in `Program.cs`.

*(Note: `Community` and `Moderation` have implemented Application commands/queries/handlers, but do not currently have HTTP controllers in `Voyara.Api`.)*
