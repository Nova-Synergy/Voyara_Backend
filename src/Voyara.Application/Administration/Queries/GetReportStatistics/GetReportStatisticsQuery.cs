using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs.Statistics;

namespace Voyara.Application.Administration.Queries.GetReportStatistics
{
    /// <summary>Returns moderation report statistics.</summary>
    public sealed record GetReportStatisticsQuery : ICachedQuery<ReportStatisticsDto>
    {
        public string CacheKey => "admin:dashboard:statistics:reports";

        public TimeSpan? Expiration => StatisticsDefaults.CacheExpiration;

        public IReadOnlyCollection<string> Tags => [StatisticsDefaults.CacheTag];
    }
}