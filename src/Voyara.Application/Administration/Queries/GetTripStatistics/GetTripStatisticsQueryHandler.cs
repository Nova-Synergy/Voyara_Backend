using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs.Statistics;
using Voyara.Domain.Repositories.Administration;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Queries.GetTripStatistics
{
    /// <summary>Handles <see cref="GetTripStatisticsQuery"/>.</summary>
    public sealed class GetTripStatisticsQueryHandler
        : IRequestHandler<GetTripStatisticsQuery, Result<TripStatisticsDto>>
    {
        private readonly IDashboardStatisticsRepository _statistics;
        private readonly IDateTime _dateTime;

        public GetTripStatisticsQueryHandler(IDashboardStatisticsRepository statistics, IDateTime dateTime)
        {
            _statistics = statistics;
            _dateTime = dateTime;
        }

        public async Task<Result<TripStatisticsDto>> Handle(
            GetTripStatisticsQuery request,
            CancellationToken cancellationToken)
        {
            var since = StatisticsDefaults.Since(_dateTime.UtcNow);
            var dto = await BuildAsync(_statistics, since, cancellationToken);
            return dto;
        }

        /// <summary>Calculates the statistics; shared with the dashboard handler so both use the same rules.</summary>
        public static async Task<TripStatisticsDto> BuildAsync(
            IDashboardStatisticsRepository statistics,
            DateTimeOffset since,
            CancellationToken cancellationToken)
        {
            var byStatus = await statistics.GetTripsByStatusAsync(cancellationToken);
            var newSince = await statistics.GetTripsCreatedSinceAsync(since, cancellationToken);

            return new TripStatisticsDto(byStatus.Values.Sum(), byStatus, newSince);
        }
    }
}
