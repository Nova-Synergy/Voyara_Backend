using Voyara.Application.Abstractions;
using Voyara.Application.AiAssistant.Commands.ArchiveConversation;
using Voyara.Application.AiAssistant.Commands.SendMessage;
using Voyara.Application.AiAssistant.Commands.UpdateRequirements;
using Voyara.Application.AiAssistant.Queries.GetConversationById;
using Voyara.Application.AiAssistant.Queries.GetConversationContext;
using Voyara.Application.AiAssistant.Services;
using Voyara.Application.Behaviors;
using Voyara.Application.Catalog.Commands.CreateDestination;
using Voyara.Application.CostEstimation.Commands.GenerateCostEstimate;
using Voyara.Application.CostEstimation.Queries.ConvertCostBreakdown;
using Voyara.Application.CostEstimation.Queries.EstimateAccommodationCost;
using Voyara.Application.CostEstimation.Queries.EstimateActivitiesCost;
using Voyara.Application.CostEstimation.Queries.EstimateTransportationCost;
using Voyara.Application.CostEstimation.Queries.GetJourneyCostBreakdown;
using Voyara.Application.CostEstimation.Services;
using Voyara.Application.Currency.Services;
using Voyara.Application.DTOs;
using Voyara.Application.OfflineInformation;
using Voyara.Application.OfflineInformation.Queries.GenerateJourneyOfflinePackage;
using Voyara.Application.OfflineInformation.Services;
using Voyara.Application.Planning.Commands.AddJourneyItem;
using Voyara.Application.Planning.Commands.CustomizeJourney;
using Voyara.Application.Planning.Commands.MoveJourneyItem;
using Voyara.Application.Planning.Commands.RemoveJourneyItem;
using Voyara.Application.Planning.Commands.UpdateJourney;
using Voyara.Application.Planning.Queries.GetJourneyById;
using Voyara.Application.Planning.Queries.ValidateJourney;
using Voyara.Application.Planning.Services;
using Voyara.Application.Trips.Commands.DeleteTrip;
using Voyara.Application.Trips.Commands.RevokeTripShare;
using Voyara.Application.Trips.Commands.ShareTrip;
using Voyara.Application.Trips.Commands.UpdateTrip;
using Voyara.Application.Trips.Queries.GetSharedTripByToken;
using Voyara.Application.Trips.Queries.GetTripById;
using Voyara.Domain.Entities.AiAssistant;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.CostEstimation;
using Voyara.Domain.Entities.TripAndJourney;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.Domain.ValueObjects;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Security;

public sealed class AuthorizationAndIdorTests
{
    [Fact]
    public async Task ConversationHandlers_ShouldRejectAnonymousAndWrongUser()
    {
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var conversation = Conversation.Create(ownerId, "en");
        var repo = new FakeConversationRepository(conversation);
        var uow = new FakeUnitOfWork();
        var ai = new FakeAiProvider();
        var ctx = new FakeAiContextService();

        foreach (var currentUser in new ICurrentUser[] { new FakeCurrentUser(null), new FakeCurrentUser(otherUserId) })
        {
            var getById = await new GetConversationByIdQueryHandler(repo, currentUser)
                .Handle(new GetConversationByIdQuery(conversation.Id), TestContext.Current.CancellationToken);
            Assert.True(getById.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, getById.Error.Type);

            var getCtx = await new GetConversationContextQueryHandler(repo, ctx, currentUser)
                .Handle(new GetConversationContextQuery(conversation.Id), TestContext.Current.CancellationToken);
            Assert.True(getCtx.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, getCtx.Error.Type);

            var sendMsg = await new SendMessageToAssistantCommandHandler(repo, ctx, ai, currentUser, uow)
                .Handle(new SendMessageToAssistantCommand(conversation.Id, "Hello"), TestContext.Current.CancellationToken);
            Assert.True(sendMsg.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, sendMsg.Error.Type);

            var updateReq = await new UpdateConversationRequirementsCommandHandler(repo, currentUser, uow)
                .Handle(new UpdateConversationRequirementsCommand(conversation.Id, "Egypt", 5, ["History"], 1000, "USD", null, null), TestContext.Current.CancellationToken);
            Assert.True(updateReq.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, updateReq.Error.Type);

            var archive = await new ArchiveConversationCommandHandler(repo, currentUser, uow)
                .Handle(new ArchiveConversationCommand(conversation.Id), TestContext.Current.CancellationToken);
            Assert.True(archive.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, archive.Error.Type);
        }
    }

    [Fact]
    public async Task TripHandlers_ShouldRejectAnonymousAndWrongUser_ForPrivateTrip()
    {
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var trip = Trip.Create(ownerId, "Cairo", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(15)), Visibility.Private);
        trip.Share(DateTime.UtcNow.AddDays(2));
        var token = trip.Shares.First().Token;
        var repo = new FakeTripRepository(trip);
        var uow = new FakeUnitOfWork();

        foreach (var currentUser in new ICurrentUser[] { new FakeCurrentUser(null), new FakeCurrentUser(otherUserId) })
        {
            var get = await new GetTripByIdQueryHandler(repo, currentUser)
                .Handle(new GetTripByIdQuery(trip.Id), TestContext.Current.CancellationToken);
            Assert.True(get.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, get.Error.Type);

            var update = await new UpdateTripCommandHandler(repo, currentUser, uow)
                .Handle(new UpdateTripCommand(trip.Id, "Hacked", trip.StartDate, trip.EndDate, Visibility.Private, null), TestContext.Current.CancellationToken);
            Assert.True(update.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, update.Error.Type);

            var share = await new ShareTripCommandHandler(repo, currentUser, uow)
                .Handle(new ShareTripCommand(trip.Id, null), TestContext.Current.CancellationToken);
            Assert.True(share.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, share.Error.Type);

            var revoke = await new RevokeTripShareCommandHandler(repo, currentUser, uow)
                .Handle(new RevokeTripShareCommand(trip.Id, token), TestContext.Current.CancellationToken);
            Assert.True(revoke.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, revoke.Error.Type);

            var delete = await new DeleteTripCommandHandler(repo, currentUser, uow)
                .Handle(new DeleteTripCommand(trip.Id), TestContext.Current.CancellationToken);
            Assert.True(delete.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, delete.Error.Type);
        }

        // Public trip should be readable anonymously, and Admin should be allowed on private trip
        var adminRes = await new GetTripByIdQueryHandler(repo, new FakeCurrentUser(Guid.NewGuid(), "Admin"))
            .Handle(new GetTripByIdQuery(trip.Id), TestContext.Current.CancellationToken);
        Assert.True(adminRes.IsSuccess);
        Assert.NotEmpty(adminRes.Value.Shares);
    }

    [Fact]
    public async Task SharedAndPublicTripQueries_ShouldNotLeakShareTokensOrOwnerIdToNonOwners()
    {
        var ownerId = Guid.NewGuid();
        var publicTrip = Trip.Create(ownerId, "Alexandria", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), Visibility.Public);
        var share1 = publicTrip.Share(DateTime.UtcNow.AddDays(2));
        publicTrip.Share(DateTime.UtcNow.AddDays(3));

        var repo = new FakeTripRepositoryWithShares(publicTrip);

        // Non-owner reading a public trip sees no share tokens and no owner UserId
        var publicRead = await new GetTripByIdQueryHandler(repo, new FakeCurrentUser(Guid.NewGuid()))
            .Handle(new GetTripByIdQuery(publicTrip.Id), TestContext.Current.CancellationToken);
        Assert.True(publicRead.IsSuccess);
        Assert.Empty(publicRead.Value.Shares);
        Assert.Equal(Guid.Empty, publicRead.Value.UserId);

        // Shared link consumer sees no other share tokens and no owner UserId
        var sharedRead = await new GetSharedTripByTokenQueryHandler(repo)
            .Handle(new GetSharedTripByTokenQuery(share1.Token), TestContext.Current.CancellationToken);
        Assert.True(sharedRead.IsSuccess);
        Assert.Empty(sharedRead.Value.Shares);
        Assert.Equal(Guid.Empty, sharedRead.Value.UserId);
    }

    [Fact]
    public async Task JourneyHandlers_ShouldRejectAnonymousAndWrongUser_ForTripLinkedAndStandaloneJourneys()
    {
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var trip = Trip.Create(ownerId, "Luxor", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(12)), Visibility.Private);
        var linkedJourney = Journey.Create("Linked", 2, false, trip.Id, ownerId);
        trip.AttachJourney(linkedJourney.Id);
        var standaloneJourney = Journey.Create("Standalone", 2, false, null, ownerId);
        var orphanJourney = Journey.Create("Orphan", 2, false, null, null);

        var journeyRepo = new FakeJourneyRepository(linkedJourney, standaloneJourney, orphanJourney);
        var tripRepo = new FakeTripRepositoryWithShares(trip);
        var destRepo = new FakeDestinationRepository();
        var uow = new FakeUnitOfWork();
        var ai = new FakeAiProvider();
        var validator = new JourneyConstraintValidator();
        var transport = new FakeTransportEstimator();
        var accommodation = new FakeAccommodationEstimator();
        var activities = new FakeActivitiesEstimator();
        var fx = new FakeCurrencyConverter();
        var offline = new FakeOfflineContentService();

        foreach (var targetJourney in new[] { linkedJourney, standaloneJourney, orphanJourney })
        {
            foreach (var caller in new ICurrentUser[] { new FakeCurrentUser(null), new FakeCurrentUser(otherUserId) })
            {
                var auth = new JourneyAccessAuthorizer(tripRepo, caller);

                Assert.Equal(ErrorType.Unauthorized, (await new GetJourneyByIdQueryHandler(journeyRepo, auth, destRepo).Handle(new GetJourneyByIdQuery(targetJourney.Id), TestContext.Current.CancellationToken)).Error.Type);
                Assert.Equal(ErrorType.Unauthorized, (await new ValidateJourneyQueryHandler(journeyRepo, validator, auth).Handle(new ValidateJourneyQuery(targetJourney.Id), TestContext.Current.CancellationToken)).Error.Type);
                Assert.Equal(ErrorType.Unauthorized, (await new UpdateJourneyCommandHandler(journeyRepo, auth, uow).Handle(new UpdateJourneyCommand(targetJourney.Id, "Hacked", null), TestContext.Current.CancellationToken)).Error.Type);
                Assert.Equal(ErrorType.Unauthorized, (await new AddJourneyItemCommandHandler(journeyRepo, destRepo, auth, uow).Handle(new AddJourneyItemCommand(targetJourney.Id, 1, Guid.NewGuid(), null, null, null, "Walking"), TestContext.Current.CancellationToken)).Error.Type);
                Assert.Equal(ErrorType.Unauthorized, (await new RemoveJourneyItemCommandHandler(journeyRepo, auth, uow).Handle(new RemoveJourneyItemCommand(targetJourney.Id, Guid.NewGuid()), TestContext.Current.CancellationToken)).Error.Type);
                Assert.Equal(ErrorType.Unauthorized, (await new MoveJourneyItemCommandHandler(journeyRepo, auth, uow).Handle(new MoveJourneyItemCommand(targetJourney.Id, Guid.NewGuid(), 1, 1), TestContext.Current.CancellationToken)).Error.Type);
                Assert.Equal(ErrorType.Unauthorized, (await new CustomizeJourneyCommandHandler(journeyRepo, ai, auth, uow).Handle(new CustomizeJourneyCommand(targetJourney.Id, "Rename to Hacked"), TestContext.Current.CancellationToken)).Error.Type);
                Assert.Equal(ErrorType.Unauthorized, (await new GenerateCostEstimateCommandHandler(journeyRepo, transport, accommodation, activities, caller, auth, uow).Handle(new GenerateCostEstimateCommand(targetJourney.Id, "USD"), TestContext.Current.CancellationToken)).Error.Type);
                Assert.Equal(ErrorType.Unauthorized, (await new GetJourneyCostBreakdownQueryHandler(journeyRepo, transport, accommodation, activities, fx, auth).Handle(new GetJourneyCostBreakdownQuery(targetJourney.Id, "USD"), TestContext.Current.CancellationToken)).Error.Type);
                Assert.Equal(ErrorType.Unauthorized, (await new ConvertCostBreakdownQueryHandler(journeyRepo, transport, accommodation, activities, fx, auth).Handle(new ConvertCostBreakdownQuery(targetJourney.Id, "EUR"), TestContext.Current.CancellationToken)).Error.Type);
                Assert.Equal(ErrorType.Unauthorized, (await new EstimateTransportationCostQueryHandler(journeyRepo, transport, auth).Handle(new EstimateTransportationCostQuery(targetJourney.Id, "USD"), TestContext.Current.CancellationToken)).Error.Type);
                Assert.Equal(ErrorType.Unauthorized, (await new EstimateAccommodationCostQueryHandler(journeyRepo, accommodation, auth).Handle(new EstimateAccommodationCostQuery(targetJourney.Id, "USD", null), TestContext.Current.CancellationToken)).Error.Type);
                Assert.Equal(ErrorType.Unauthorized, (await new EstimateActivitiesCostQueryHandler(journeyRepo, activities, auth).Handle(new EstimateActivitiesCostQuery(targetJourney.Id, "USD"), TestContext.Current.CancellationToken)).Error.Type);
                Assert.Equal(ErrorType.Unauthorized, (await new GenerateJourneyOfflinePackageQueryHandler(journeyRepo, offline, auth).Handle(new GenerateJourneyOfflinePackageQuery(targetJourney.Id, ["en"], null), TestContext.Current.CancellationToken)).Error.Type);
            }
        }

        // Owner succeeds on both trip-linked and standalone journeys
        var ownerAuth = new JourneyAccessAuthorizer(tripRepo, new FakeCurrentUser(ownerId));
        Assert.True((await new GetJourneyByIdQueryHandler(journeyRepo, ownerAuth, destRepo).Handle(new GetJourneyByIdQuery(linkedJourney.Id), TestContext.Current.CancellationToken)).IsSuccess);
        Assert.True((await new GetJourneyByIdQueryHandler(journeyRepo, ownerAuth, destRepo).Handle(new GetJourneyByIdQuery(standaloneJourney.Id), TestContext.Current.CancellationToken)).IsSuccess);
    }

    [Fact]
    public async Task AuthorizationBehavior_ShouldRequireAdmin_ForCreateDestinationCommand()
    {
        var touristBehavior = new AuthorizationBehavior<CreateDestinationCommand, Result<Guid>>(
            new FakeCurrentUser(Guid.NewGuid(), "Tourist"));

        var result = await touristBehavior.Handle(
            new CreateDestinationCommand(Guid.NewGuid(), Guid.NewGuid(), 60, "en", "Pyramids", "Desc", null, 30.0, 31.0),
            _ => Task.FromResult(Result.Success(Guid.NewGuid())),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }

    private sealed class FakeCurrentUser(Guid? userId, params string[] roles) : ICurrentUser
    {
        public Guid? UserId => userId;
        public string? Email => userId.HasValue ? "user@voyara.test" : null;
        public bool IsAuthenticated => userId.HasValue;
        public bool IsInRole(string role) => roles.Contains(role, StringComparer.OrdinalIgnoreCase);
    }

    private sealed class FakeConversationRepository(Conversation conversation) : IConversationRepository
    {
        public Task<Conversation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(conversation.Id == id ? conversation : null);

        public Task<IReadOnlyList<Conversation>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Conversation>>(conversation.UserId == userId ? [conversation] : []);

        public Task<IReadOnlyList<Conversation>> GetPagedByUserIdAsync(Guid userId, int skip, int take, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Conversation>>(Array.Empty<Conversation>());

        public Task<int> CountByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(conversation.UserId == userId ? 1 : 0);

        public void Add(Conversation c) { }
        public void Update(Conversation c) { }
    }

    private sealed class FakeTripRepository(Trip trip) : ITripRepository
    {
        public Task<Trip?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(trip.Id == id ? trip : null);

        public Task<Trip?> GetByJourneyIdAsync(Guid journeyId, CancellationToken cancellationToken = default)
            => Task.FromResult(trip.JourneyId == journeyId || trip.Journey?.Id == journeyId ? trip : null);

        public Task<IReadOnlyList<Trip>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Trip>>(trip.UserId == userId ? [trip] : []);

        public Task<Trip?> GetByShareTokenAsync(string token, CancellationToken cancellationToken = default)
            => Task.FromResult<Trip?>(null);

        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(trip.Id == id);

        public Task<(IReadOnlyList<Trip> Items, int TotalCount)> GetPagedByUserIdAsync(Guid userId, TripStatus? status, int skip, int take, CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<Trip>, int)>((Array.Empty<Trip>(), 0));

        public void Add(Trip t) { }
        public void Update(Trip t) { }
        public void Delete(Trip t) { }
    }

    private sealed class FakeAiProvider : IAiProvider
    {
        public Task<AiCompletion> GetCompletionAsync(string prompt, CancellationToken cancellationToken = default)
            => Task.FromResult(new AiCompletion("AI response"));
    }

    private sealed class FakeAiContextService : IAiContextService
    {
        public Task<AiConversationContextDto> BuildContextAsync(Conversation conversation, string? searchHint = null, int maxDestinations = 5, CancellationToken cancellationToken = default)
            => Task.FromResult(new AiConversationContextDto(conversation.Id, conversation.Language, conversation.State.ToString(), null, Array.Empty<CatalogContextDestinationDto>()));

        public string FormatPrompt(Conversation conversation, AiConversationContextDto context, int recentMessageCount = 8)
            => "prompt";
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeTripRepositoryWithShares(Trip trip) : ITripRepository
    {
        public Task<Trip?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(trip.Id == id ? trip : null);
        public Task<Trip?> GetByJourneyIdAsync(Guid journeyId, CancellationToken cancellationToken = default) => Task.FromResult(trip.JourneyId == journeyId ? trip : null);
        public Task<IReadOnlyList<Trip>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Trip>>([]);
        public Task<(IReadOnlyList<Trip> Items, int TotalCount)> GetPagedByUserIdAsync(Guid userId, TripStatus? status, int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<(IReadOnlyList<Trip>, int)>(([], 0));
        public Task<Trip?> GetByShareTokenAsync(string token, CancellationToken cancellationToken = default) => Task.FromResult(trip.Shares.Any(s => s.Token == token && s.IsActive) ? trip : null);
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(trip.Id == id);
        public void Add(Trip t) { }
        public void Update(Trip t) { }
        public void Delete(Trip t) { }
    }

    private sealed class FakeJourneyRepository(params Journey[] journeys) : IJourneyRepository
    {
        public Task<Journey?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(journeys.FirstOrDefault(j => j.Id == id));
        public Task<Journey?> GetLatestForUserAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult<Journey?>(null);
        public void Add(Journey journey) { }
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(journeys.Any(j => j.Id == id));
        public Task<IReadOnlyList<Journey>> GetRecommendedCandidatesAsync(int? totalDays, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Journey>>([]);
    }

    private sealed class FakeDestinationRepository : IDestinationRepository
    {
        public Task<Destination?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<Destination?>(null);
        public Task<IReadOnlyList<Destination>> GetByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Destination>>([]);
        public Task<IReadOnlyList<Destination>> SearchAsync(string? searchTerm, DestinationStatus? status, int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Destination>>([]);
        public Task<IReadOnlyList<Destination>> SearchAsync(DestinationSearchCriteria criteria, int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Destination>>([]);
        public Task<int> CountAsync(string? searchTerm, DestinationStatus? status, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<int> CountAsync(DestinationSearchCriteria criteria, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public void Add(Destination destination) { }
    }

    private sealed class FakeTransportEstimator : ITransportationCostEstimator
    {
        public Task<Result<CategoryCostEstimateResponse>> EstimateAsync(Journey journey, string currency = "USD", CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Success(new CategoryCostEstimateResponse("Transportation", 0m, 0m, 0m, currency, [])));
        public Task<Result<(IReadOnlyList<CostLine> Lines, CostRange Range)>> CalculateDomainLinesAsync(Journey journey, string currency, CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Success<(IReadOnlyList<CostLine>, CostRange)>(([], CostRange.Create(Money.Create(0m, currency), Money.Create(0m, currency)))));
    }

    private sealed class FakeAccommodationEstimator : IAccommodationCostEstimator
    {
        public Task<Result<CategoryCostEstimateResponse>> EstimateAsync(Journey journey, string currency = "USD", string? tier = null, CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Success(new CategoryCostEstimateResponse("Accommodation", 0m, 0m, 0m, currency, [])));
        public Task<Result<(IReadOnlyList<CostLine> Lines, CostRange Range)>> CalculateDomainLinesAsync(Journey journey, string currency, string? tier = null, CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Success<(IReadOnlyList<CostLine>, CostRange)>(([], CostRange.Create(Money.Create(0m, currency), Money.Create(0m, currency)))));
    }

    private sealed class FakeActivitiesEstimator : IActivitiesCostEstimator
    {
        public Task<Result<CategoryCostEstimateResponse>> EstimateAsync(Journey journey, string currency = "USD", CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Success(new CategoryCostEstimateResponse("Activities", 0m, 0m, 0m, currency, [])));
        public Task<Result<(IReadOnlyList<CostLine> Lines, CostRange Range)>> CalculateDomainLinesAsync(Journey journey, string currency, CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Success<(IReadOnlyList<CostLine>, CostRange)>(([], CostRange.Create(Money.Create(0m, currency), Money.Create(0m, currency)))));
    }

    private sealed class FakeCurrencyConverter : ICurrencyConverter
    {
        public Task<Result<ExchangeQuote>> GetQuoteAsync(string from, string to, CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Success(new ExchangeQuote(from, to, 1m, 2, DateTimeOffset.UtcNow, false)));
    }

    private sealed class FakeOfflineContentService : IOfflineContentService
    {
        public Task<IReadOnlyList<DestinationOfflineDataResponse>> GetDestinationsAsync(
            IReadOnlyCollection<Guid> destinationIds,
            IReadOnlyList<string>? languages,
            ResolvedOfflineFilter filter,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<DestinationOfflineDataResponse>>([]);

        public Task<GeneralOfflineContent> GetGeneralContentAsync(
            ResolvedOfflineFilter filter,
            IReadOnlyCollection<string> defaultHostCountryCodes,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new GeneralOfflineContent([], [], []));

        public Task<Result<OfflinePackageResponse>> BuildPackageAsync(
            IReadOnlyList<Guid> destinationIds,
            IReadOnlyList<string>? languages,
            ResolvedOfflineFilter filter,
            Guid? journeyId,
            IReadOnlyList<OfflineItineraryDayPlan>? itinerary,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Result.Failure<OfflinePackageResponse>(Error.NotFound("None", "None")));
    }
}
