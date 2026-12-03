using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs.Statistics;
using Voyara.Domain.Repositories.Administration;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Queries.GetReportStatistics
{
    /// <summary>Handles <see cref="GetReportStatisticsQuery"/>.</summary>
    public sealed class GetReportStatisticsQueryHandler
        : IRequestHandler<GetReportStatisticsQuery, Result<ReportStatisticsDto>>
    {
        private readonly IDashboardStatisticsRepository _statistics;
        private readonly IDateTime _dateTime;

        public GetReportStatisticsQueryHandler(IDashboardStatisticsRepository statistics, IDateTime dateTime)
        {
            _statistics = statistics;
            _dateTime = dateTime;
        }

        public async Task<Result<ReportStatisticsDto>> Handle(
            GetReportStatisticsQuery request,
            CancellationToken cancellationToken)
        {
            var since = StatisticsDefaults.Since(_dateTime.UtcNow);
            var dto = await BuildAsync(_statistics, since, cancellationToken);
            return dto;
        }

        /// <summary>Calculates the statistics; shared with the dashboard handler so both use the same rules.</summary>
        public static async Task<ReportStatisticsDto> BuildAsync(
            IDashboardStatisticsRepository statistics,
            DateTimeOffset since,
            CancellationToken cancellationToken)
        {
            var byStatus = await statistics.GetReportsByStatusAsync(cancellationToken);
            var newSince = await statistics.GetReportsCreatedSinceAsync(since, cancellationToken);

            return new ReportStatisticsDto(byStatus.Values.Sum(), byStatus, newSince);
        }
    }
}