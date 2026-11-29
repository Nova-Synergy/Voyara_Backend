using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Administration.Queries.GetCommunityStatistics;
using Voyara.Application.Administration.Queries.GetDestinationStatistics;
using Voyara.Application.Administration.Queries.GetReportStatistics;
using Voyara.Application.Administration.Queries.GetTripStatistics;
using Voyara.Application.Administration.Queries.GetUserStatistics;
using Voyara.Application.DTOs.Statistics;
using Voyara.Domain.Repositories.Administration;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Queries.GetDashboardStatistics
{
    /// <summary>
    /// Handles <see cref="GetDashboardStatisticsQuery"/> by reusing the calculation of each
    /// section handler, so the dashboard and the individual endpoints always agree.
    /// </summary>
    public sealed class GetDashboardStatisticsQueryHandler
        : IRequestHandler<GetDashboardStatisticsQuery, Result<DashboardStatisticsDto>>
    {
        private readonly IDashboardStatisticsRepository _statistics;
        private readonly IDateTime _dateTime;

        public GetDashboardStatisticsQueryHandler(IDashboardStatisticsRepository statistics, IDateTime dateTime)
        {
            _statistics = statistics;
            _dateTime = dateTime;
        }

        public async Task<Result<DashboardStatisticsDto>> Handle(
            GetDashboardStatisticsQuery request,
            CancellationToken cancellationToken)
        {
            var since = StatisticsDefaults.Since(_dateTime.UtcNow);

            // Sequential on purpose: a DbContext cannot run queries in parallel.
            var users = await GetUserStatisticsQueryHandler.BuildAsync(_statistics, since, cancellationToken);
            var destinations = await GetDestinationStatisticsQueryHandler.BuildAsync(_statistics, since, cancellationToken);
            var trips = await GetTripStatisticsQueryHandler.BuildAsync(_statistics, since, cancellationToken);
            var community = await GetCommunityStatisticsQueryHandler.BuildAsync(_statistics, since, cancellationToken);
            var reports = await GetReportStatisticsQueryHandler.BuildAsync(_statistics, since, cancellationToken);

            return new DashboardStatisticsDto(users, destinations, trips, community, reports);
        }
    }

    /// <summary>
    /// Handles <see cref="GetDashboardStatisticsQuery"/> by reusing the calculation of each
    /// section handler, so the dashboard and the individual endpoints always agree.
    /// </summary>
    public sealed class GetDashboardStatisticsQueryHandler
        : IRequestHandler<GetDashboardStatisticsQuery, Result<DashboardStatisticsDto>>
    {
        private readonly IDashboardStatisticsRepository _statistics;
        private readonly IDateTime _dateTime;

        public GetDashboardStatisticsQueryHandler(IDashboardStatisticsRepository statistics, IDateTime dateTime)
        {
            _statistics = statistics;
            _dateTime = dateTime;
        }

        public async Task<Result<DashboardStatisticsDto>> Handle(
            GetDashboardStatisticsQuery request,
            CancellationToken cancellationToken)
        {
            var since = StatisticsDefaults.Since(_dateTime.UtcNow);

            // Sequential on purpose: a DbContext cannot run queries in parallel.
            var users = await GetUserStatisticsQueryHandler.BuildAsync(_statistics, since, cancellationToken);
            var destinations = await GetDestinationStatisticsQueryHandler.BuildAsync(_statistics, since, cancellationToken);
            var trips = await GetTripStatisticsQueryHandler.BuildAsync(_statistics, since, cancellationToken);
            var community = await GetCommunityStatisticsQueryHandler.BuildAsync(_statistics, since, cancellationToken);
            var reports = await GetReportStatisticsQueryHandler.BuildAsync(_statistics, since, cancellationToken);

            return new DashboardStatisticsDto(users, destinations, trips, community, reports);
        }
    }
}