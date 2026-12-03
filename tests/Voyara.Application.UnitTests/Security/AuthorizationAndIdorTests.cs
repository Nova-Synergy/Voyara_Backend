using Voyara.Application.Abstractions;
using Voyara.Application.AiAssistant.Commands.ArchiveConversation;
using Voyara.Application.AiAssistant.Commands.SendMessage;
using Voyara.Application.AiAssistant.Commands.UpdateRequirements;
using Voyara.Application.AiAssistant.Queries.GetConversationById;
using Voyara.Application.AiAssistant.Queries.GetConversationContext;
using Voyara.Application.AiAssistant.Services;
using Voyara.Application.Behaviors;
using Voyara.Application.Catalog.Commands.CreateDestination;
using Voyara.Application.DTOs;
using Voyara.Application.Trips.Commands.DeleteTrip;
using Voyara.Application.Trips.Commands.RevokeTripShare;
using Voyara.Application.Trips.Commands.ShareTrip;
using Voyara.Application.Trips.Commands.UpdateTrip;
using Voyara.Application.Trips.Queries.GetTripById;
using Voyara.Domain.Entities.AiAssistant;
using Voyara.Domain.Entities.TripAndJourney;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.TripAndJourney;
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
                .Handle(new GetConversationByIdQuery(conversation.Id), CancellationToken.None);
            Assert.True(getById.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, getById.Error.Type);

            var getCtx = await new GetConversationContextQueryHandler(repo, ctx, currentUser)
                .Handle(new GetConversationContextQuery(conversation.Id), CancellationToken.None);
            Assert.True(getCtx.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, getCtx.Error.Type);

            var sendMsg = await new SendMessageToAssistantCommandHandler(repo, ctx, ai, currentUser, uow)
                .Handle(new SendMessageToAssistantCommand(conversation.Id, "Hello"), CancellationToken.None);
            Assert.True(sendMsg.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, sendMsg.Error.Type);

            var updateReq = await new UpdateConversationRequirementsCommandHandler(repo, currentUser, uow)
                .Handle(new UpdateConversationRequirementsCommand(conversation.Id, "Egypt", 5, ["History"], 1000, "USD", null, null), CancellationToken.None);
            Assert.True(updateReq.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, updateReq.Error.Type);

            var archive = await new ArchiveConversationCommandHandler(repo, currentUser, uow)
                .Handle(new ArchiveConversationCommand(conversation.Id), CancellationToken.None);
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
                .Handle(new GetTripByIdQuery(trip.Id), CancellationToken.None);
            Assert.True(get.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, get.Error.Type);

            var update = await new UpdateTripCommandHandler(repo, currentUser, uow)
                .Handle(new UpdateTripCommand(trip.Id, "Hacked", trip.StartDate, trip.EndDate, Visibility.Private, null), CancellationToken.None);
            Assert.True(update.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, update.Error.Type);

            var share = await new ShareTripCommandHandler(repo, currentUser, uow)
                .Handle(new ShareTripCommand(trip.Id, null), CancellationToken.None);
            Assert.True(share.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, share.Error.Type);

            var revoke = await new RevokeTripShareCommandHandler(repo, currentUser, uow)
                .Handle(new RevokeTripShareCommand(trip.Id, token), CancellationToken.None);
            Assert.True(revoke.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, revoke.Error.Type);

            var delete = await new DeleteTripCommandHandler(repo, currentUser, uow)
                .Handle(new DeleteTripCommand(trip.Id), CancellationToken.None);
            Assert.True(delete.IsFailure);
            Assert.Equal(ErrorType.Unauthorized, delete.Error.Type);
        }

        // Public trip should be readable anonymously, and Admin should be allowed on private trip
        var adminRes = await new GetTripByIdQueryHandler(repo, new FakeCurrentUser(Guid.NewGuid(), "Admin"))
            .Handle(new GetTripByIdQuery(trip.Id), CancellationToken.None);
        Assert.True(adminRes.IsSuccess);
    }

    [Fact]
    public async Task AuthorizationBehavior_ShouldRequireAdmin_ForCreateDestinationCommand()
    {
        var touristBehavior = new AuthorizationBehavior<CreateDestinationCommand, Result<Guid>>(
            new FakeCurrentUser(Guid.NewGuid(), "Tourist"));

        var result = await touristBehavior.Handle(
            new CreateDestinationCommand("Pyramids", "Desc", 30.0, 31.0),
            _ => Task.FromResult(Result.Success(Guid.NewGuid())),
            CancellationToken.None);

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
        public Task<string> GetCompletionAsync(string prompt, CancellationToken cancellationToken = default)
            => Task.FromResult("AI response");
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
}
