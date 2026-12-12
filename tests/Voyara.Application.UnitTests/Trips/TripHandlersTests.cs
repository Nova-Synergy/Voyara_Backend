using Voyara.Application.Abstractions;
using Voyara.Application.Trips.Commands.CreateTrip;
using Voyara.Application.Trips.Queries.GetMyTrips;
using Voyara.Application.Trips.Queries.GetSharedTripByToken;
using Voyara.Domain.Entities.TripAndJourney;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.TripAndJourney;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Trips;

public sealed class TripHandlersTests
{
    [Fact]
    public async Task CreateTrip_ShouldFail_WhenUnauthenticated()
    {
        var repo = new FakeTripRepository();
        var handler = new CreateTripCommandHandler(repo, new FakeJourneyRepository(), new FakeCurrentUser(null), new FakeUnitOfWork());

        var result = await handler.Handle(
            new CreateTripCommand("Trip", new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12), Visibility.Private),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }

    [Fact]
    public async Task CreateTrip_ShouldSucceed_WhenAuthenticatedAndValid()
    {
        var userId = Guid.NewGuid();
        var repo = new FakeTripRepository();
        var uow = new FakeUnitOfWork();
        var handler = new CreateTripCommandHandler(repo, new FakeJourneyRepository(), new FakeCurrentUser(userId), uow);

        var result = await handler.Handle(
            new CreateTripCommand("Alexandria", new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12), Visibility.Private),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Single(repo.Trips);
        Assert.Equal(1, uow.SaveCalls);
    }

    [Fact]
    public async Task GetSharedTripByToken_ShouldRejectExpiredOrRevokedShares()
    {
        var trip = Trip.Create(Guid.NewGuid(), "Luxor", new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 14), Visibility.Private);
        var share = trip.Share(DateTime.UtcNow.AddHours(1));
        var repo = new FakeTripRepository(trip);

        var handler = new GetSharedTripByTokenQueryHandler(repo);
        var okResult = await handler.Handle(new GetSharedTripByTokenQuery(share.Token), TestContext.Current.CancellationToken);
        Assert.True(okResult.IsSuccess);

        trip.RevokeShare(share.Token);
        var revokedResult = await handler.Handle(new GetSharedTripByTokenQuery(share.Token), TestContext.Current.CancellationToken);
        Assert.True(revokedResult.IsFailure);
    }

    [Fact]
    public async Task GetMyTrips_ShouldReturnPagedTrips()
    {
        var userId = Guid.NewGuid();
        var trip = Trip.Create(userId, "Aswan", new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 14));
        var repo = new FakeTripRepository(trip);
        var handler = new GetMyTripsQueryHandler(repo, new FakeCurrentUser(userId));

        var result = await handler.Handle(new GetMyTripsQuery(1, 10, null), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value.Items);
        Assert.Equal(1, result.Value.TotalCount);
    }

    private sealed class FakeCurrentUser(Guid? userId) : ICurrentUser
    {
        public Guid? UserId => userId;
        public string? Email => userId.HasValue ? "user@voyara.test" : null;
        public bool IsAuthenticated => userId.HasValue;
        public bool IsInRole(string role) => false;
    }

    private sealed class FakeTripRepository : ITripRepository
    {
        public List<Trip> Trips { get; } = new();
        public FakeTripRepository(params Trip[] trips) => Trips.AddRange(trips);

        public Task<Trip?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(Trips.FirstOrDefault(t => t.Id == id));

        public Task<Trip?> GetByJourneyIdAsync(Guid journeyId, CancellationToken cancellationToken = default)
            => Task.FromResult(Trips.FirstOrDefault(t => t.JourneyId == journeyId || t.Journey?.Id == journeyId));

        public Task<IReadOnlyList<Trip>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Trip>>(Trips.Where(t => t.UserId == userId).ToList());

        public Task<Trip?> GetByShareTokenAsync(string token, CancellationToken cancellationToken = default)
            => Task.FromResult(Trips.FirstOrDefault(t => t.Shares.Any(s => s.Token == token && s.IsActive)));

        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(Trips.Any(t => t.Id == id));

        public Task<(IReadOnlyList<Trip> Items, int TotalCount)> GetPagedByUserIdAsync(Guid userId, TripStatus? status, int skip, int take, CancellationToken cancellationToken = default)
        {
            var matched = Trips.Where(t => t.UserId == userId && (!status.HasValue || t.Status == status.Value)).ToList();
            return Task.FromResult<(IReadOnlyList<Trip>, int)>((matched.Skip(skip).Take(take).ToList(), matched.Count));
        }

        public void Add(Trip trip) => Trips.Add(trip);
        public void Update(Trip trip) { }
        public void Delete(Trip trip) => Trips.Remove(trip);
    }

    private sealed class FakeJourneyRepository : IJourneyRepository
    {
        public Task<Journey?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<Journey?>(null);
        public Task<Journey?> GetLatestForUserAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult<Journey?>(null);
        public void Add(Journey journey) { }
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<IReadOnlyList<Journey>> GetRecommendedCandidatesAsync(int? totalDays, int take, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Journey>>(Array.Empty<Journey>());
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCalls { get; private set; }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCalls++;
            return Task.FromResult(1);
        }
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
