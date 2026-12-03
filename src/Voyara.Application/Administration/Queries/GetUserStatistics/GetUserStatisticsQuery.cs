using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs.Statistics;

namespace Voyara.Application.Administration.Queries.GetUserStatistics
{
    /// <summary>Returns user statistics.</summary>
    public sealed record GetUserStatisticsQuery : ICachedQuery<UserStatisticsDto>
    {
        public string CacheKey => "admin:dashboard:statistics:users";

        public TimeSpan? Expiration => StatisticsDefaults.CacheExpiration;

        public IReadOnlyCollection<string> Tags => [StatisticsDefaults.CacheTag];
    }
}