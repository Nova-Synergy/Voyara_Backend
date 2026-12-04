
using Voyara.Application.Abstractions;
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
    public async Task UpdateDestination_ShouldReturnNotFound_WhenMissing()
    {
        var repo = new FakeDestinationRepository();
        var uow = new FakeUnitOfWork();
        var handler = new UpdateDestinationCommandHandler(repo, uow);

        var result = await handler.Handle(
            new UpdateDestinationCommand(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                60,
                30.0,
                31.0),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal(0, uow.SaveCalls);
    }

    [Fact]
    public async Task UpdateDestination_ShouldReturnConflict_WhenArchived()
    {
        var repo = new FakeDestinationRepository();
        var destination = CreateDestination();
        destination.Archive();
        repo.Destinations.Add(destination);

        var uow = new FakeUnitOfWork();
        var handler = new UpdateDestinationCommandHandler(repo, uow);

        var result = await handler.Handle(
            new UpdateDestinationCommand(
                destination.Id,
                Guid.NewGuid(),
                Guid.NewGuid(),
                120,
                31.0,
                32.0),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal(0, uow.SaveCalls);
    }

    [Fact]
    public async Task UpdateDestination_ShouldUpdateFields_WhenNotArchived()
    {
        var repo = new FakeDestinationRepository();
        var destination = CreateDestination();
        repo.Destinations.Add(destination);

        var uow = new FakeUnitOfWork();
        var handler = new UpdateDestinationCommandHandler(repo, uow);

        var newCityId = Guid.NewGuid();
        var newCategoryId = Guid.NewGuid();

        var result = await handler.Handle(
            new UpdateDestinationCommand(
                destination.Id,
                newCityId,
                newCategoryId,
                120,
                31.0,
                32.0),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(newCityId, destination.CityId);
        Assert.Equal(newCategoryId, destination.CategoryId);
        Assert.Equal(120, destination.EstimatedVisitMinutes);
        Assert.Equal(31.0, destination.Location.Latitude);
        Assert.Equal(32.0, destination.Location.Longitude);
        Assert.Equal(1, uow.SaveCalls);
    }

    private static Destination CreateDestination()
    {
        var location = GeoPoint.Create(30.0, 31.0).Value;

        return Destination.Create(
            location,
            Guid.NewGuid(),
            Guid.NewGuid(),
            60,
            "en",
            "Test Destination",
            "Test description",
            null);
    }

    private sealed class FakeDestinationRepository : IDestinationRepository
    {
        public List<Destination> Destinations { get; } = new();

        public Task<Destination?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                Destinations.FirstOrDefault(destination => destination.Id == id));
        }

        public Task<IReadOnlyList<Destination>> SearchAsync(
            DestinationSearchCriteria criteria,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Destination>>(
                Destinations.Skip(skip).Take(take).ToArray());
        }

        public Task<int> CountAsync(
            DestinationSearchCriteria criteria,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Destinations.Count);
        }

        public Task<IReadOnlyList<Destination>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Destination>>(
                Destinations
                    .Where(destination => ids.Contains(destination.Id))
                    .ToArray());
        }

        public void Add(Destination destination)
        {
            Destinations.Add(destination);
        }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCalls { get; private set; }

        public Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            SaveCalls++;
            return Task.FromResult(1);
        }

        public Task BeginTransactionAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task CommitTransactionAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task RollbackTransactionAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
