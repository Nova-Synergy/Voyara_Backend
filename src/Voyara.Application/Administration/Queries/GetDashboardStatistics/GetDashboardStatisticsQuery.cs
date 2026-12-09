using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs.Statistics;

namespace Voyara.Application.Administration.Queries.GetDashboardStatistics
{
    /// <summary>Returns the consolidated admin dashboard statistics.</summary>
    public sealed record GetDashboardStatisticsQuery : ICachedQuery<DashboardStatisticsDto>
    {
        public string CacheKey => "admin:dashboard:statistics";

        public TimeSpan? Expiration => StatisticsDefaults.CacheExpiration;

        public IReadOnlyCollection<string> Tags => [StatisticsDefaults.CacheTag];
    }
}