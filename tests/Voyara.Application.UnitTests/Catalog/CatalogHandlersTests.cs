using Voyara.Application.Abstractions;
using Voyara.Application.Catalog.Commands.ArchiveDestination;
using Voyara.Application.Catalog.Commands.CreateDestination;
using Voyara.Application.Catalog.Commands.PublishDestination;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.ValueObjects;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Catalog;

public sealed class CatalogHandlersTests
{
    [Fact]
    public async Task CreateDestination_ShouldRejectInvalidCoordinates()
    {
        var handler = new CreateDestinationCommandHandler(new FakeDestinationRepository(), new FakeUnitOfWork());
        var result = await handler.Handle(new CreateDestinationCommand("Bad", null, 120.0, 31.0), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public async Task PublishAndArchiveDestination_ShouldHandleLifecycleAndMissing()
    {
        var repo = new FakeDestinationRepository();
        var uow = new FakeUnitOfWork();
        var create = new CreateDestinationCommandHandler(repo, uow);
        var created = await create.Handle(new CreateDestinationCommand("Karnak", "Temple", 25.7188, 32.6573), CancellationToken.None);
        Assert.True(created.IsSuccess);

        var publish = new PublishDestinationCommandHandler(repo, uow);
        Assert.True((await publish.Handle(new PublishDestinationCommand(created.Value), CancellationToken.None)).IsSuccess);
        Assert.True((await publish.Handle(new PublishDestinationCommand(Guid.NewGuid()), CancellationToken.None)).IsFailure);

        var archive = new ArchiveDestinationCommandHandler(repo, uow);
        Assert.True((await archive.Handle(new ArchiveDestinationCommand(created.Value), CancellationToken.None)).IsSuccess);
    }

    private sealed class FakeDestinationRepository : IDestinationRepository
    {
        private readonly List<Destination> _items = new();
        public Task<Destination?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(d => d.Id == id));
        public Task<IReadOnlyList<Destination>> SearchAsync(string? searchTerm, DestinationStatus? status, int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Destination>>(_items);
        public Task<int> CountAsync(string? searchTerm, DestinationStatus? status, CancellationToken cancellationToken = default) => Task.FromResult(_items.Count);
        public void Add(Destination destination) => _items.Add(destination);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
