using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs.Statistics;

namespace Voyara.Application.Administration.Queries.GetDestinationStatistics
{
    /// <summary>Returns destination statistics.</summary>
    public sealed record GetDestinationStatisticsQuery : ICachedQuery<DestinationStatisticsDto>
    {
        public string CacheKey => "admin:dashboard:statistics:destinations";

        public TimeSpan? Expiration => StatisticsDefaults.CacheExpiration;

        public IReadOnlyCollection<string> Tags => [StatisticsDefaults.CacheTag];
    }
}