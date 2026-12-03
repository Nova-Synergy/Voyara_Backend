using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs.Statistics;
using Voyara.Domain.Repositories.Administration;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Queries.GetCommunityStatistics
{

    /// <summary>Handles <see cref="GetCommunityStatisticsQuery"/>.</summary>
    public sealed class GetCommunityStatisticsQueryHandler
        : IRequestHandler<GetCommunityStatisticsQuery, Result<CommunityStatisticsDto>>
    {
        private readonly IDashboardStatisticsRepository _statistics;
        private readonly IDateTime _dateTime;

        public GetCommunityStatisticsQueryHandler(IDashboardStatisticsRepository statistics, IDateTime dateTime)
        {
            _statistics = statistics;
            _dateTime = dateTime;
        }

        public async Task<Result<CommunityStatisticsDto>> Handle(
            GetCommunityStatisticsQuery request,
            CancellationToken cancellationToken)
        {
            var since = StatisticsDefaults.Since(_dateTime.UtcNow);
            var dto = await BuildAsync(_statistics, since, cancellationToken);
            return dto;
        }

        /// <summary>Calculates the statistics; shared with the dashboard handler so both use the same rules.</summary>
        public static async Task<CommunityStatisticsDto> BuildAsync(
            IDashboardStatisticsRepository statistics,
            DateTimeOffset since,
            CancellationToken cancellationToken)
        {
            var reviewsByStatus = await statistics.GetReviewsByStatusAsync(cancellationToken);
            var reviewsNewSince = await statistics.GetReviewsCreatedSinceAsync(since, cancellationToken);
            var suggestionsByStatus = await statistics.GetSuggestionsByStatusAsync(cancellationToken);

            return new CommunityStatisticsDto(
                reviewsByStatus.Values.Sum(),
                reviewsByStatus,
                reviewsNewSince,
                suggestionsByStatus.Values.Sum(),
                suggestionsByStatus);
        }
    }
}