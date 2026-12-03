using Voyara.Application.Abstractions;
using Voyara.Application.Planning.Commands.AddJourneyItem;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.TripAndJourney;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.Domain.ValueObjects;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Planning;

public sealed class JourneyHandlersTests
{
    [Fact]
    public async Task AddJourneyItem_ShouldReturnNotFound_WhenJourneyMissing()
    {
        var handler = new AddJourneyItemCommandHandler(new FakeJourneyRepository(), new FakeDestinationRepository(), new FakeUnitOfWork());
        var result = await handler.Handle(new AddJourneyItemCommand(Guid.NewGuid(), 1, Guid.NewGuid(), null, TimeSpan.FromHours(9), TimeSpan.FromHours(11), "Walking"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task AddJourneyItem_ShouldReturnNotFound_WhenDestinationMissing()
    {
        var journey = Journey.Create("Trip", 2, false, Guid.NewGuid());
        var handler = new AddJourneyItemCommandHandler(new FakeJourneyRepository(journey), new FakeDestinationRepository(), new FakeUnitOfWork());
        var result = await handler.Handle(new AddJourneyItemCommand(journey.Id, 1, Guid.NewGuid(), null, TimeSpan.FromHours(9), TimeSpan.FromHours(11), "Walking"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task AddJourneyItem_ShouldSucceed_WhenValid()
    {
        var journey = Journey.Create("Trip", 2, false, Guid.NewGuid());
        var destination = Destination.Create("Museum", "Desc", GeoPoint.Create(30.0, 31.0).Value);
        var uow = new FakeUnitOfWork();
        var handler = new AddJourneyItemCommandHandler(new FakeJourneyRepository(journey), new FakeDestinationRepository(destination), uow);

        var result = await handler.Handle(new AddJourneyItemCommand(journey.Id, 1, destination.Id, null, TimeSpan.FromHours(9), TimeSpan.FromHours(11), "Car"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, uow.SaveCalls);
        Assert.Single(journey.Days.First(d => d.DayNumber == 1).Items);
    }

    private sealed class FakeJourneyRepository(params Journey[] journeys) : IJourneyRepository
    {
        public Task<Journey?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(journeys.FirstOrDefault(j => j.Id == id));
        public void Add(Journey journey) { }
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<IReadOnlyList<Journey>> GetRecommendedCandidatesAsync(int? totalDays, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Journey>>(Array.Empty<Journey>());
    }

    private sealed class FakeDestinationRepository(params Destination[] destinations) : IDestinationRepository
    {
        public Task<Destination?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(destinations.FirstOrDefault(d => d.Id == id));
        public Task<IReadOnlyList<Destination>> SearchAsync(string? searchTerm, DestinationStatus? status, int skip, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Destination>>(destinations);
        public Task<int> CountAsync(string? searchTerm, DestinationStatus? status, CancellationToken cancellationToken = default) => Task.FromResult(destinations.Length);
        public void Add(Destination destination) { }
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
