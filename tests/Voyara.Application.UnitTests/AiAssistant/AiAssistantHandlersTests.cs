using Voyara.Application.Abstractions;
using Voyara.Application.AiAssistant.Commands.CreateConversation;
using Voyara.Application.AiAssistant.Commands.SendMessage;
using Voyara.Application.AiAssistant.Queries.GetMyConversations;
using Voyara.Application.AiAssistant.Services;
using Voyara.Application.DTOs;
using Voyara.Domain.Entities.AiAssistant;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.AiAssistant;

public sealed class AiAssistantHandlersTests
{
    [Fact]
    public async Task CreateConversation_ShouldRejectUnauthenticated()
    {
        var handler = new CreateConversationCommandHandler(new FakeConversationRepository(), new FakeCurrentUser(null), new FakeUnitOfWork());
        var result = await handler.Handle(new CreateConversationCommand("en"), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }

    [Fact]
    public async Task CreateConversation_ShouldSeedArabicGreeting_WhenLanguageIsArabic()
    {
        var repo = new FakeConversationRepository();
        var uow = new FakeUnitOfWork();
        var handler = new CreateConversationCommandHandler(repo, new FakeCurrentUser(Guid.NewGuid()), uow);

        var result = await handler.Handle(new CreateConversationCommand("ar"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("ar", result.Value.Language);
        Assert.Single(result.Value.Messages);
        Assert.Contains("فويارا", result.Value.Messages[0].Content);
        Assert.Equal(1, uow.SaveCalls);
    }

    [Fact]
    public async Task SendMessage_ShouldRejectEmptyContent_AndArchivedConversation()
    {
        var userId = Guid.NewGuid();
        var conv = Conversation.Create(userId, "en");
        conv.Archive();
        var handler = new SendMessageToAssistantCommandHandler(
            new FakeConversationRepository(conv),
            new FakeAiContextService(),
            new FakeAiProvider(),
            new FakeCurrentUser(userId),
            new FakeUnitOfWork());

        var emptyRes = await handler.Handle(new SendMessageToAssistantCommand(conv.Id, " "), TestContext.Current.CancellationToken);
        Assert.True(emptyRes.IsFailure);
        Assert.Equal(ErrorType.Validation, emptyRes.Error.Type);

        var archivedRes = await handler.Handle(new SendMessageToAssistantCommand(conv.Id, "Hi"), TestContext.Current.CancellationToken);
        Assert.True(archivedRes.IsFailure);
        Assert.Equal(ErrorType.Conflict, archivedRes.Error.Type);
    }

    [Fact]
    public async Task GetMyConversations_ShouldRejectAnonymous_AndReturnPagedForOwner()
    {
        var userId = Guid.NewGuid();
        var conv = Conversation.Create(userId, "en");
        var repo = new FakeConversationRepository(conv);

        var anonRes = await new GetMyConversationsQueryHandler(repo, new FakeCurrentUser(null))
            .Handle(new GetMyConversationsQuery(1, 10), TestContext.Current.CancellationToken);
        Assert.True(anonRes.IsFailure);
        Assert.Equal(ErrorType.Unauthorized, anonRes.Error.Type);

        var ownerRes = await new GetMyConversationsQueryHandler(repo, new FakeCurrentUser(userId))
            .Handle(new GetMyConversationsQuery(0, 500), TestContext.Current.CancellationToken);
        Assert.True(ownerRes.IsSuccess);
        Assert.Equal(1, ownerRes.Value.Page);
        Assert.Equal(100, ownerRes.Value.PageSize);
        Assert.Single(ownerRes.Value.Items);
    }

    private sealed class FakeCurrentUser(Guid? userId) : ICurrentUser
    {
        public Guid? UserId => userId;
        public string? Email => "test@voyara.test";
        public bool IsAuthenticated => userId.HasValue;
        public bool IsInRole(string role) => false;
    }

    private sealed class FakeConversationRepository(params Conversation[] initial) : IConversationRepository
    {
        private readonly List<Conversation> _items = [.. initial];
        public Task<Conversation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(c => c.Id == id));
        public Task<IReadOnlyList<Conversation>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Conversation>>(_items.Where(c => c.UserId == userId).ToList());
        public Task<IReadOnlyList<Conversation>> GetPagedByUserIdAsync(Guid userId, int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Conversation>>(_items.Where(c => c.UserId == userId).Skip(skip).Take(take).ToList());
        public Task<int> CountByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(_items.Count(c => c.UserId == userId));
        public void Add(Conversation c) => _items.Add(c);
        public void Update(Conversation c) { }
    }

    private sealed class FakeAiProvider : IAiProvider
    {
        public Task<AiCompletion> GetCompletionAsync(string prompt, CancellationToken cancellationToken = default) => Task.FromResult(new AiCompletion("Reply", 3));
    }

    private sealed class FakeAiContextService : IAiContextService
    {
        public Task<AiConversationContextDto> BuildContextAsync(Conversation conversation, string? searchHint = null, int maxDestinations = 5, CancellationToken cancellationToken = default)
            => Task.FromResult(new AiConversationContextDto(conversation.Id, conversation.Language, conversation.State.ToString(), null, Array.Empty<CatalogContextDestinationDto>()));
        public string FormatPrompt(Conversation conversation, AiConversationContextDto context, int recentMessageCount = 8) => "prompt";
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCalls { get; private set; }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) { SaveCalls++; return Task.FromResult(1); }
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
