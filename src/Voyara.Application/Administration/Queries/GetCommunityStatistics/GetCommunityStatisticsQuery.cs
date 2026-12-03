using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs.Statistics;

namespace Voyara.Application.Administration.Queries.GetCommunityStatistics
{
    /// <summary>Returns community statistics (reviews and place suggestions).</summary>
    public sealed record GetCommunityStatisticsQuery : ICachedQuery<CommunityStatisticsDto>
    {
        public string CacheKey => "admin:dashboard:statistics:community";

        public TimeSpan? Expiration => StatisticsDefaults.CacheExpiration;

        public IReadOnlyCollection<string> Tags => [StatisticsDefaults.CacheTag];
    }
}
