
using Voyara.Application.Abstractions;
using Voyara.Application.Planning.Commands.AddJourneyItem;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.TripAndJourney;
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
        var handler = new AddJourneyItemCommandHandler(
            new FakeJourneyRepository(),
            new FakeDestinationRepository(),
            new FakeUnitOfWork());

        var result = await handler.Handle(
            new AddJourneyItemCommand(
                Guid.NewGuid(),
                1,
                Guid.NewGuid(),
                null,
                TimeSpan.FromHours(9),
                TimeSpan.FromHours(11),
                "Walking"),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task AddJourneyItem_ShouldReturnNotFound_WhenDestinationMissing()
    {
        var journey = Journey.Create("Trip", 2);

        var handler = new AddJourneyItemCommandHandler(
            new FakeJourneyRepository(journey),
            new FakeDestinationRepository(),
            new FakeUnitOfWork());

        var result = await handler.Handle(
            new AddJourneyItemCommand(
                journey.Id,
                1,
                Guid.NewGuid(),
                null,
                TimeSpan.FromHours(9),
                TimeSpan.FromHours(11),
                "Walking"),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task AddJourneyItem_ShouldSucceed_WhenValid()
    {
        var journey = Journey.Create("Trip", 2);
        var destination = CreateDestination();
        var uow = new FakeUnitOfWork();

        var handler = new AddJourneyItemCommandHandler(
            new FakeJourneyRepository(journey),
            new FakeDestinationRepository(destination),
            uow);

        var result = await handler.Handle(
            new AddJourneyItemCommand(
                journey.Id,
                1,
                destination.Id,
                null,
                TimeSpan.FromHours(9),
                TimeSpan.FromHours(11),
                "Car"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, uow.SaveCalls);

        var day = journey.Days.First(item => item.DayNumber == 1);
        Assert.Single(day.Items);
        Assert.Equal(destination.Id, day.Items.Single().DestinationId);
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
            "Museum",
            "Description",
            null);
    }

    private sealed class FakeJourneyRepository(params Journey[] journeys)
        : IJourneyRepository
    {
        public Task<Journey?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                journeys.FirstOrDefault(journey => journey.Id == id));
        }

        public void Add(Journey journey)
        {
        }

        public Task<bool> ExistsAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(journeys.Any(journey => journey.Id == id));
        }

        public Task<IReadOnlyList<Journey>> GetRecommendedCandidatesAsync(
            int? totalDays,
            int take,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Journey>>(
                Array.Empty<Journey>());
        }
    }

    private sealed class FakeDestinationRepository(params Destination[] destinations)
        : IDestinationRepository
    {
        public Task<Destination?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                destinations.FirstOrDefault(destination => destination.Id == id));
        }

        public Task<IReadOnlyList<Destination>> SearchAsync(
            DestinationSearchCriteria criteria,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Destination>>(
                destinations.Skip(skip).Take(take).ToArray());
        }

        public Task<int> CountAsync(
            DestinationSearchCriteria criteria,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(destinations.Length);
        }

        public Task<IReadOnlyList<Destination>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Destination>>(
                destinations
                    .Where(destination => ids.Contains(destination.Id))
                    .ToArray());
        }

        public void Add(Destination destination)
        {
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
