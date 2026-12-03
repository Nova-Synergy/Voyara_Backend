using Voyara.Application.Abstractions;
using Voyara.Application.Catalog.Commands.CreateDestination;
using Voyara.Application.Catalog.Commands.UpdateDestination;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.ValueObjects;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Catalog;

public sealed class DestinationsHandlersTests
{
    [Fact]
    public async Task CreateDestination_ShouldCreateDraftDestination_WhenValid()
    {
        var repo = new FakeDestinationRepository();
        var uow = new FakeUnitOfWork();
        var handler = new CreateDestinationCommandHandler(repo, uow);

        var cmd = new CreateDestinationCommand(
            CityId: 1,
            CategoryId: Guid.NewGuid(),
            EstimatedVisitMinutes: 90,
            LanguageCode: "en",
            Name: "Pyramids of Giza",
            Description: "Ancient wonder",
            CultureNotes: "Dress modestly",
            Latitude: 29.9792,
            Longitude: 31.1342);

        var result = await handler.Handle(cmd, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Single(repo.Destinations);
        Assert.Equal(DestinationStatus.Draft, repo.Destinations[0].Status);
        Assert.Equal(1, uow.SaveCalls);
    }

    [Fact]
    public async Task UpdateDestination_ShouldReturnNotFound_WhenMissing()
    {
        var repo = new FakeDestinationRepository();
        var uow = new FakeUnitOfWork();
        var handler = new UpdateDestinationCommandHandler(repo, uow);

        var result = await handler.Handle(
            new UpdateDestinationCommand(Guid.NewGuid(), 1, Guid.NewGuid(), 60, 30.0, 31.0),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task UpdateDestination_ShouldReturnConflict_WhenArchived()
    {
        var repo = new FakeDestinationRepository();
        var location = GeoPoint.Create(30.0, 31.0).Value;
        var destination = Destination.Create(location, 1, Guid.NewGuid(), 60, "en", "Test", null, null);
        destination.Archive();
        repo.Destinations.Add(destination);
        var uow = new FakeUnitOfWork();
        var handler = new UpdateDestinationCommandHandler(repo, uow);

        var result = await handler.Handle(
            new UpdateDestinationCommand(destination.Id, 2, Guid.NewGuid(), 120, 31.0, 32.0),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal(0, uow.SaveCalls);
    }

    [Fact]
    public async Task UpdateDestination_ShouldUpdateFields_WhenNotArchived()
    {
        var repo = new FakeDestinationRepository();
        var location = GeoPoint.Create(30.0, 31.0).Value;
        var destination = Destination.Create(location, 1, Guid.NewGuid(), 60, "en", "Test", null, null);
        repo.Destinations.Add(destination);
        var uow = new FakeUnitOfWork();
        var handler = new UpdateDestinationCommandHandler(repo, uow);
        var newCategory = Guid.NewGuid();

        var result = await handler.Handle(
            new UpdateDestinationCommand(destination.Id, 2, newCategory, 120, 31.0, 32.0),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, destination.CityId);
        Assert.Equal(newCategory, destination.CategoryId);
        Assert.Equal(120, destination.EstimatedVisitMinutes);
        Assert.Equal(1, uow.SaveCalls);
    }

    private sealed class FakeDestinationRepository : IDestinationRepository
    {
        public List<Destination> Destinations { get; } = new();

        public Task<Destination?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(Destinations.FirstOrDefault(d => d.Id == id));

        public Task<IReadOnlyList<Destination>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Destination>>(Destinations);

        public void Add(Destination destination) => Destinations.Add(destination);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCalls { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCalls++;
            return Task.FromResult(1);
        }
    }
}
