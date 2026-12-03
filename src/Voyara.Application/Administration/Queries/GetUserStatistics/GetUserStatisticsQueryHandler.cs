using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs.Statistics;
using Voyara.Domain.Repositories.Administration;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Queries.GetUserStatistics
{
    /// <summary>Handles <see cref="GetUserStatisticsQuery"/>.</summary>
    public sealed class GetUserStatisticsQueryHandler
        : IRequestHandler<GetUserStatisticsQuery, Result<UserStatisticsDto>>
    {
        private readonly IDashboardStatisticsRepository _statistics;
        private readonly IDateTime _dateTime;

        public GetUserStatisticsQueryHandler(IDashboardStatisticsRepository statistics, IDateTime dateTime)
        {
            _statistics = statistics;
            _dateTime = dateTime;
        }

        public async Task<Result<UserStatisticsDto>> Handle(
            GetUserStatisticsQuery request,
            CancellationToken cancellationToken)
        {
            var since = StatisticsDefaults.Since(_dateTime.UtcNow);
            var dto = await BuildAsync(_statistics, since, cancellationToken);
            return dto;
        }

        /// <summary>Calculates the statistics; shared with the dashboard handler so both use the same rules.</summary>
        public static async Task<UserStatisticsDto> BuildAsync(
            IDashboardStatisticsRepository statistics,
            DateTimeOffset since,
            CancellationToken cancellationToken)
        {
            var (total, active, newSince) = await statistics.GetUserTotalsAsync(since, cancellationToken);
            var byRole = await statistics.GetUsersByRoleAsync(cancellationToken);

            return new UserStatisticsDto(total, active, total - active, newSince, byRole);
        }
    }
}