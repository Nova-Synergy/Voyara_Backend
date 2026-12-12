
using Voyara.Application.Abstractions;
using Voyara.Application.Planning.Commands.AddJourneyItem;
using Voyara.Application.Planning.Services;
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
    private static readonly Guid OwnerId = Guid.NewGuid();

    // CA1859: Return the concrete type instead of the interface.
    private static JourneyAccessAuthorizer CreateAuthorizer(Guid? userId = null)
        => new JourneyAccessAuthorizer(
            new FakeTripRepository(),
            new FakeCurrentUser(userId ?? OwnerId));

    [Fact]
    public void AddJourneyDay_ShouldAppendNextSequentialDay_AndRespectThirtyDayLimit()
    {
        var journey = Journey.Create("Trip", 2, false, null, OwnerId);

        var added = journey.AddDay();

        Assert.Equal(3, added.DayNumber);
        Assert.Equal(3, journey.TotalDays);
        Assert.Equal(3, journey.Days.Count);
        Assert.Throws<InvalidOperationException>(() => Journey.Create("Long Trip", 30).AddDay());
    }

    [Fact]
    public async Task AddJourneyItem_ShouldReturnNotFound_WhenJourneyMissing()
    {
        var handler = new AddJourneyItemCommandHandler(
            new FakeJourneyRepository(),
            new FakeDestinationRepository(),
            CreateAuthorizer(),
            new FakeUnitOfWork());

        var result = await handler.Handle(
            new AddJourneyItemCommand(
                Guid.NewGuid(), 1, Guid.NewGuid(), null,
                TimeSpan.FromHours(9), TimeSpan.FromHours(11), "Walking"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task AddJourneyItem_ShouldReturnNotFound_WhenDestinationMissing()
    {
        var journey = Journey.Create("Trip", 2, false, null, OwnerId);

        var handler = new AddJourneyItemCommandHandler(
            new FakeJourneyRepository(journey),
            new FakeDestinationRepository(),
            CreateAuthorizer(),
            new FakeUnitOfWork());

        var result = await handler.Handle(
            new AddJourneyItemCommand(
                journey.Id, 1, Guid.NewGuid(), null,
                TimeSpan.FromHours(9), TimeSpan.FromHours(11), "Walking"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task AddJourneyItem_ShouldSucceed_WhenValid()
    {
        var journey = Journey.Create("Trip", 2, false, null, OwnerId);
        var destination = Destination.Create(
            "Museum",
            "Desc",
            GeoPoint.Create(30.0, 31.0).Value);

        var uow = new FakeUnitOfWork();

        var handler = new AddJourneyItemCommandHandler(
            new FakeJourneyRepository(journey),
            new FakeDestinationRepository(destination),
            CreateAuthorizer(),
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
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, uow.SaveCalls);

        var day = journey.Days.First(item => item.DayNumber == 1);

        Assert.Single(day.Items);
        Assert.Equal(destination.Id, day.Items.Single().DestinationId);
    }

    private sealed class FakeCurrentUser(Guid? userId) : ICurrentUser
    {
        public Guid? UserId => userId;

        public string? Email =>
            userId.HasValue ? "user@voyara.test" : null;

        public bool IsAuthenticated => userId.HasValue;

        public bool IsInRole(string role) => false;
    }

    private sealed class FakeTripRepository : ITripRepository
    {
        public Task<Trip?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
            => Task.FromResult<Trip?>(null);

        public Task<Trip?> GetByJourneyIdAsync(
            Guid journeyId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<Trip?>(null);

        public Task<IReadOnlyList<Trip>> GetByUserIdAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Trip>>(Array.Empty<Trip>());

        public Task<(IReadOnlyList<Trip> Items, int TotalCount)> GetPagedByUserIdAsync(
            Guid userId,
            TripStatus? status,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<Trip>, int)>(
                (Array.Empty<Trip>(), 0));

        public Task<Trip?> GetByShareTokenAsync(
            string token,
            CancellationToken cancellationToken = default)
            => Task.FromResult<Trip?>(null);

        public Task<bool> ExistsAsync(
            Guid id,
            CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public void Add(Trip trip) { }

        public void Update(Trip trip) { }

        public void Delete(Trip trip) { }
    }

    private sealed class FakeJourneyRepository(params Journey[] journeys)
        : IJourneyRepository
    {
        public Task<Journey?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
            => Task.FromResult(journeys.FirstOrDefault(j => j.Id == id));

        public Task<Journey?> GetLatestForUserAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult<Journey?>(null);

        public void Add(Journey journey) { }

        public Task<bool> ExistsAsync(
            Guid id,
            CancellationToken cancellationToken = default)
            => Task.FromResult(journeys.Any(j => j.Id == id));

        public Task<IReadOnlyList<Journey>> GetRecommendedCandidatesAsync(
            int? totalDays,
            int take,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Journey>>(
                journeys.Take(take).ToArray());
    }

    private sealed class FakeDestinationRepository(params Destination[] destinations)
        : IDestinationRepository
    {
        public Task<Destination?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
            => Task.FromResult(destinations.FirstOrDefault(d => d.Id == id));

        public Task<IReadOnlyList<Destination>> GetByIdsAsync(
            IReadOnlyList<Guid> ids,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Destination>>(
                destinations.Where(d => ids.Contains(d.Id)).ToArray());

        public Task<IReadOnlyList<Destination>> SearchAsync(
            string? searchTerm,
            DestinationStatus? status,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Destination>>(
                destinations.Skip(skip).Take(take).ToArray());

        public Task<IReadOnlyList<Destination>> SearchAsync(
            DestinationSearchCriteria criteria,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Destination>>(
                destinations.Skip(skip).Take(take).ToArray());

        public void Add(Destination destination) { }

        public Task<int> CountAsync(
            string? searchTerm,
            DestinationStatus? status,
            CancellationToken cancellationToken = default)
            => Task.FromResult(destinations.Length);

        public Task<int> CountAsync(
            DestinationSearchCriteria criteria,
            CancellationToken cancellationToken = default)
            => Task.FromResult(destinations.Length);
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
            => Task.CompletedTask;

        public Task CommitTransactionAsync(
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task RollbackTransactionAsync(
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
