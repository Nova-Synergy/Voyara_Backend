using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using Voyara.Domain.Entities.Community;
using Voyara.Domain.Entities.TripAndJourney;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Administration;

namespace Voyara.Infrastructure.Persistence.Repositories.Administration
{


    /// <summary>
    /// EF Core implementation of <see cref="IDashboardStatisticsRepository"/>.
    /// All queries are untracked aggregates executed in the database.
    /// </summary>
    public sealed class DashboardStatisticsRepository : IDashboardStatisticsRepository
    {
        private readonly VoyaraDbContext _context;

        public DashboardStatisticsRepository(VoyaraDbContext context)
        {
            _context = context;
        }

        public async Task<(int Total, int Active, int NewSince)> GetUserTotalsAsync(
            DateTimeOffset since,
            CancellationToken cancellationToken = default)
        {
            var row = await _context.Users
                .AsNoTracking()
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Total = g.Count(),
                    Active = g.Count(u => u.IsActive),
                    NewSince = g.Count(u => u.CreatedAt >= since)
                })
                .FirstOrDefaultAsync(cancellationToken);

            return row is null ? (0, 0, 0) : (row.Total, row.Active, row.NewSince);
        }

        public async Task<IReadOnlyDictionary<string, int>> GetUsersByRoleAsync(
            CancellationToken cancellationToken = default)
        {
            var rows = await _context.Users
                .AsNoTracking()
                .SelectMany(u => u.Roles)
                .GroupBy(r => r.Name)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            return rows.ToDictionary(r => r.Key, r => r.Count);
        }

        public Task<IReadOnlyDictionary<DestinationStatus, int>> GetDestinationsByStatusAsync(
            CancellationToken cancellationToken = default)
            => CountByStatusAsync(_context.Destinations, d => d.Status, cancellationToken);

        public Task<int> GetDestinationsCreatedSinceAsync(
            DateTimeOffset since,
            CancellationToken cancellationToken = default)
            => _context.Destinations.AsNoTracking().CountAsync(d => d.CreatedAt >= since, cancellationToken);

        public Task<IReadOnlyDictionary<string, int>> GetDestinationsByCategoryAsync(
            CancellationToken cancellationToken = default)
            => CountByAsync(_context.Destinations, d => d.Category.Code, cancellationToken);

        public Task<IReadOnlyDictionary<Guid, int>> GetDestinationsByCityAsync(
            CancellationToken cancellationToken = default)
            => CountByAsync(_context.Destinations, d => d.CityId, cancellationToken);

        public Task<IReadOnlyDictionary<TripStatus, int>> GetTripsByStatusAsync(
            CancellationToken cancellationToken = default)
            => CountByStatusAsync(_context.Trips.Where(t => !t.IsDeleted), t => t.Status, cancellationToken);

        public Task<int> GetTripsCreatedSinceAsync(
            DateTimeOffset since,
            CancellationToken cancellationToken = default)
            => _context.Trips
                .AsNoTracking()
                .CountAsync(t => !t.IsDeleted && t.CreatedAt >= since, cancellationToken);

        public Task<IReadOnlyDictionary<ReviewStatus, int>> GetReviewsByStatusAsync(
            CancellationToken cancellationToken = default)
            => CountByStatusAsync(_context.Set<Review>(), r => r.Status, cancellationToken);

        public Task<int> GetReviewsCreatedSinceAsync(
            DateTimeOffset since,
            CancellationToken cancellationToken = default)
            => _context.Set<Review>().AsNoTracking().CountAsync(r => r.CreatedAt >= since, cancellationToken);

        public Task<IReadOnlyDictionary<SuggestionStatus, int>> GetSuggestionsByStatusAsync(
            CancellationToken cancellationToken = default)
            => CountByStatusAsync(_context.Set<PlaceSuggestion>(), s => s.Status, cancellationToken);

        public Task<IReadOnlyDictionary<ReportStatus, int>> GetReportsByStatusAsync(
            CancellationToken cancellationToken = default)
            => CountByStatusAsync(_context.Reports, r => r.Status, cancellationToken);

        public Task<int> GetReportsCreatedSinceAsync(
            DateTimeOffset since,
            CancellationToken cancellationToken = default)
            => _context.Reports.AsNoTracking().CountAsync(r => r.CreatedAt >= since, cancellationToken);

        /// <summary>Groups the query by <paramref name="key"/> and counts each group in the database.</summary>
        private static async Task<IReadOnlyDictionary<TKey, int>> CountByAsync<TEntity, TKey>(
            IQueryable<TEntity> query,
            Expression<Func<TEntity, TKey>> key,
            CancellationToken cancellationToken)
            where TEntity : class
            where TKey : notnull
        {
            var rows = await query
                .AsNoTracking()
                .GroupBy(key)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            return rows.ToDictionary(r => r.Key, r => r.Count);
        }

        /// <summary>Same as <see cref="CountByAsync{TEntity,TKey}"/>, but lists every enum value, using 0 for absent ones.</summary>
        private static async Task<IReadOnlyDictionary<TStatus, int>> CountByStatusAsync<TEntity, TStatus>(
            IQueryable<TEntity> query,
            Expression<Func<TEntity, TStatus>> status,
            CancellationToken cancellationToken)
            where TEntity : class
            where TStatus : struct, Enum
        {
            var counts = new Dictionary<TStatus, int>(await CountByAsync(query, status, cancellationToken));

            foreach (var value in Enum.GetValues<TStatus>())
            {
                counts.TryAdd(value, 0);
            }

            return counts;
        }
    }


}
