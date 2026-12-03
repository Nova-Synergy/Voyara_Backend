using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs.Statistics;
using Voyara.Domain.Repositories.Administration;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Queries.GetDestinationStatistics
{
    /// <summary>Handles <see cref="GetDestinationStatisticsQuery"/>.</summary>
    public sealed class GetDestinationStatisticsQueryHandler
        : IRequestHandler<GetDestinationStatisticsQuery, Result<DestinationStatisticsDto>>
    {
        private readonly IDashboardStatisticsRepository _statistics;
        private readonly IDateTime _dateTime;

        public GetDestinationStatisticsQueryHandler(IDashboardStatisticsRepository statistics, IDateTime dateTime)
        {
            _statistics = statistics;
            _dateTime = dateTime;
        }

        public async Task<Result<DestinationStatisticsDto>> Handle(
            GetDestinationStatisticsQuery request,
            CancellationToken cancellationToken)
        {
            var since = StatisticsDefaults.Since(_dateTime.UtcNow);
            var dto = await BuildAsync(_statistics, since, cancellationToken);
            return dto;
        }

        /// <summary>Calculates the statistics; shared with the dashboard handler so both use the same rules.</summary>
        public static async Task<DestinationStatisticsDto> BuildAsync(
            IDashboardStatisticsRepository statistics,
            DateTimeOffset since,
            CancellationToken cancellationToken)
        {
            var byStatus = await statistics.GetDestinationsByStatusAsync(cancellationToken);
            var newSince = await statistics.GetDestinationsCreatedSinceAsync(since, cancellationToken);
            var byCategory = await statistics.GetDestinationsByCategoryAsync(cancellationToken);
            var byCity = await statistics.GetDestinationsByCityAsync(cancellationToken);

            return new DestinationStatisticsDto(byStatus.Values.Sum(), byStatus, newSince, byCategory, byCity);
        }
    }
}