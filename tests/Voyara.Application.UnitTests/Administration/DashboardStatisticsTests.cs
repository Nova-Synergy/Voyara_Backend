using Voyara.Application.Abstractions;
using Voyara.Application.Administration.Queries.GetDashboardStatistics;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Administration;
using Xunit;

namespace Voyara.Application.UnitTests.Administration;

public sealed class DashboardStatisticsTests
{
    [Fact]
    public async Task GetDashboardStatistics_ShouldAggregateAllSections()
    {
        var repo = new FakeDashboardStatisticsRepository();
        var clock = new FakeDateTime(new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero));
        var handler = new GetDashboardStatisticsQueryHandler(repo, clock);

        var result = await handler.Handle(new GetDashboardStatisticsQuery(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(10, result.Value.Users.Total);
        Assert.Equal(5, result.Value.Destinations.NewLast30Days);
        Assert.Equal(3, result.Value.Trips.NewLast30Days);
        Assert.Equal(2, result.Value.Community.ReviewsNewLast30Days);
        Assert.Equal(1, result.Value.Reports.NewLast30Days);
    }

    private sealed class FakeDateTime(DateTimeOffset now) : IDateTime
    {
        public DateTimeOffset UtcNow => now;
    }

    private sealed class FakeDashboardStatisticsRepository : IDashboardStatisticsRepository
    {
        public Task<(int Total, int Active, int NewSince)> GetUserTotalsAsync(DateTimeOffset since, CancellationToken cancellationToken = default)
            => Task.FromResult((10, 8, 2));

        public Task<IReadOnlyDictionary<string, int>> GetUsersByRoleAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<string, int>>(new Dictionary<string, int> { ["Tourist"] = 9 });

        public Task<IReadOnlyDictionary<DestinationStatus, int>> GetDestinationsByStatusAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<DestinationStatus, int>>(new Dictionary<DestinationStatus, int> { [DestinationStatus.Published] = 4 });

        public Task<int> GetDestinationsCreatedSinceAsync(DateTimeOffset since, CancellationToken cancellationToken = default)
            => Task.FromResult(5);

        public Task<IReadOnlyDictionary<string, int>> GetDestinationsByCategoryAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<string, int>>(new Dictionary<string, int> { ["museum"] = 4 });

        public Task<IReadOnlyDictionary<Guid, int>> GetDestinationsByCityAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<Guid, int>>(new Dictionary<Guid, int> { [Guid.NewGuid()] = 4 });

        public Task<IReadOnlyDictionary<TripStatus, int>> GetTripsByStatusAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<TripStatus, int>>(new Dictionary<TripStatus, int> { [TripStatus.Upcoming] = 3 });

        public Task<int> GetTripsCreatedSinceAsync(DateTimeOffset since, CancellationToken cancellationToken = default)
            => Task.FromResult(3);

        public Task<IReadOnlyDictionary<ReviewStatus, int>> GetReviewsByStatusAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<ReviewStatus, int>>(new Dictionary<ReviewStatus, int> { [ReviewStatus.Approved] = 2 });

        public Task<int> GetReviewsCreatedSinceAsync(DateTimeOffset since, CancellationToken cancellationToken = default)
            => Task.FromResult(2);

        public Task<IReadOnlyDictionary<SuggestionStatus, int>> GetSuggestionsByStatusAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<SuggestionStatus, int>>(new Dictionary<SuggestionStatus, int> { [SuggestionStatus.Pending] = 1 });

        public Task<IReadOnlyDictionary<ReportStatus, int>> GetReportsByStatusAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<ReportStatus, int>>(new Dictionary<ReportStatus, int> { [ReportStatus.Reported] = 1 });

        public Task<int> GetReportsCreatedSinceAsync(DateTimeOffset since, CancellationToken cancellationToken = default)
            => Task.FromResult(1);
    }
}
