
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
    public async Task CreateDestination_ShouldCreateDraftDestination_WhenValid()
    {
        var repo = new FakeDestinationRepository();
        var uow = new FakeUnitOfWork();
        var handler = new CreateDestinationCommandHandler(repo, uow);

        var cmd = new CreateDestinationCommand(
            CityId: Guid.NewGuid(),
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
            new UpdateDestinationCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 60, 30.0, 31.0),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal(0, uow.SaveCalls);
    }

    [Fact]
    public async Task UpdateDestination_ShouldReturnConflict_WhenArchived()
    {
        var repo = new FakeDestinationRepository();
        var location = GeoPoint.Create(30.0, 31.0).Value;
        var destination = Destination.Create(location, Guid.NewGuid(), Guid.NewGuid(), 60, "en", "Test", null, null);
        destination.Archive();
        repo.Destinations.Add(destination);

        var uow = new FakeUnitOfWork();
        var handler = new UpdateDestinationCommandHandler(repo, uow);

        var result = await handler.Handle(
            new UpdateDestinationCommand(destination.Id, Guid.NewGuid(), Guid.NewGuid(), 120, 31.0, 32.0),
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
        var destination = Destination.Create(location, Guid.NewGuid(), Guid.NewGuid(), 60, "en", "Test", null, null);
        repo.Destinations.Add(destination);

        var uow = new FakeUnitOfWork();
        var handler = new UpdateDestinationCommandHandler(repo, uow);
        var newCity = Guid.NewGuid();
        var newCategory = Guid.NewGuid();

        var result = await handler.Handle(
            new UpdateDestinationCommand(destination.Id, newCity, newCategory, 120, 31.0, 32.0),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(newCity, destination.CityId);
        Assert.Equal(newCategory, destination.CategoryId);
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

        public Task<IReadOnlyList<Destination>> SearchAsync(
            string? searchTerm,
            DestinationStatus? status,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
        {
            var query = Filter(searchTerm, status).Skip(Math.Max(0, skip)).Take(Math.Max(1, take)).ToList();
            return Task.FromResult<IReadOnlyList<Destination>>(query);
        }

        public void Add(Destination destination) => Destinations.Add(destination);

        public Task<int> CountAsync(string? searchTerm, DestinationStatus? status, CancellationToken cancellationToken = default)
            => Task.FromResult(Filter(searchTerm, status).Count());

        private IEnumerable<Destination> Filter(string? searchTerm, DestinationStatus? status)
        {
            var query = Destinations.AsEnumerable();
            if (status is not null)
                query = query.Where(d => d.Status == status);
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLowerInvariant();
                query = query.Where(d => d.Translations.Any(t =>
                    t.Name.ToLowerInvariant().Contains(term)
                    || (t.Description != null && t.Description.ToLowerInvariant().Contains(term))));
            }

            return query;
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

        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
