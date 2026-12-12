using Voyara.Application.Abstractions;
using Voyara.Application.LocalInfo.Commands.CreateAwarenessArticle;
using Voyara.Application.LocalInfo.Commands.DeleteAwarenessArticle;
using Voyara.Application.LocalInfo.Queries.GetAwarenessArticleById;
using Voyara.Application.LocalInfo.Queries.GetAwarenessArticles;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.LocalInfo;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.LocalInfo;

public sealed class AwarenessArticlesHandlersTests
{
    [Fact]
    public async Task GetAwarenessArticles_ShouldClampPageToAtLeastOne()
    {
        var repo = new FakeAwarenessArticleRepository();
        var handler = new GetAwarenessArticlesQueryHandler(repo);

        var result = await handler.Handle(new GetAwarenessArticlesQuery(0, 20), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, repo.LastPageNumber);
        Assert.Equal(1, result.Value.Page);
    }

    [Fact]
    public async Task CreateAndDeleteAwarenessArticle_ShouldPersistAndRemove()
    {
        var repo = new FakeAwarenessArticleRepository();
        var uow = new FakeUnitOfWork();
        var create = new CreateAwarenessArticleCommandHandler(repo, uow);

        var createResult = await create.Handle(
            new CreateAwarenessArticleCommand("Tip", "Body", "Safety", "Gov"),
            TestContext.Current.CancellationToken);

        Assert.True(createResult.IsSuccess);
        Assert.Single(repo.Articles);

        var delete = new DeleteAwarenessArticleCommandHandler(repo, uow);
        var deleteResult = await delete.Handle(new DeleteAwarenessArticleCommand(createResult.Value), TestContext.Current.CancellationToken);

        Assert.True(deleteResult.IsSuccess);
        Assert.Empty(repo.Articles);
    }

    [Fact]
    public async Task GetAwarenessArticleById_ShouldReturnNotFound_WhenMissing()
    {
        var repo = new FakeAwarenessArticleRepository();
        var handler = new GetAwarenessArticleByIdQueryHandler(repo);

        var result = await handler.Handle(new GetAwarenessArticleByIdQuery(Guid.NewGuid()), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    private sealed class FakeAwarenessArticleRepository : IAwarenessArticleRepository
    {
        public List<AwarenessArticle> Articles { get; } = new();
        public int LastPageNumber { get; private set; }

        public Task<AwarenessArticle?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(Articles.FirstOrDefault(a => a.Id == id));

        public Task<(IReadOnlyList<AwarenessArticle> Items, int TotalCount)> GetPagedAsync(
            int pageNumber,
            int pageSize,
            string? topic = null,
            ContentStatus? status = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            LastPageNumber = pageNumber;
            return Task.FromResult<(IReadOnlyList<AwarenessArticle>, int)>((Articles, Articles.Count));
        }

        public Task<IReadOnlyList<AwarenessArticle>> ListPublishedAsync(string? topic, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<AwarenessArticle>>(Articles.Where(a => a.Status == ContentStatus.Published).ToList());

        public void Add(AwarenessArticle article) => Articles.Add(article);

        public void Remove(AwarenessArticle article) => Articles.Remove(article);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
