using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs.Statistics;

namespace Voyara.Application.Administration.Queries.GetTripStatistics
{
    /// <summary>Returns trip statistics.</summary>
    public sealed record GetTripStatisticsQuery : ICachedQuery<TripStatisticsDto>
    {
        public string CacheKey => "admin:dashboard:statistics:trips";

        public TimeSpan? Expiration => StatisticsDefaults.CacheExpiration;

        public IReadOnlyCollection<string> Tags => [StatisticsDefaults.CacheTag];
    }
}