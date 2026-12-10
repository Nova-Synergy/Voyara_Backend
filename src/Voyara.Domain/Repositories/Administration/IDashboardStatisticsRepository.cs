using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Voyara.Domain.Enums;

namespace Voyara.Domain.Repositories.Administration
{
    /// <summary>
    /// Read-only aggregate queries that back the admin dashboard statistics.
    /// Every method is calculated by the database and returns counts only, never entities.
    /// </summary>
    public interface IDashboardStatisticsRepository
    {
        /// <summary>Total, active and newly created users (created at or after <paramref name="since"/>).</summary>
        Task<(int Total, int Active, int NewSince)> GetUserTotalsAsync(
            DateTimeOffset since,
            CancellationToken cancellationToken = default);

        /// <summary>Number of users holding each role, keyed by role name.</summary>
        Task<IReadOnlyDictionary<string, int>> GetUsersByRoleAsync(
            CancellationToken cancellationToken = default);

        /// <summary>Number of destinations in every <see cref="DestinationStatus"/>.</summary>
        Task<IReadOnlyDictionary<DestinationStatus, int>> GetDestinationsByStatusAsync(
            CancellationToken cancellationToken = default);

        /// <summary>Number of destinations created at or after <paramref name="since"/>.</summary>
        Task<int> GetDestinationsCreatedSinceAsync(
            DateTimeOffset since,
            CancellationToken cancellationToken = default);

        /// <summary>Number of destinations per category, keyed by category code.</summary>
        Task<IReadOnlyDictionary<string, int>> GetDestinationsByCategoryAsync(
            CancellationToken cancellationToken = default);

        /// <summary>Number of destinations per city, keyed by city id.</summary>
        Task<IReadOnlyDictionary<Guid, int>> GetDestinationsByCityAsync(
            CancellationToken cancellationToken = default);

        /// <summary>Number of trips in every <see cref="TripStatus"/>.</summary>
        Task<IReadOnlyDictionary<TripStatus, int>> GetTripsByStatusAsync(
            CancellationToken cancellationToken = default);

        /// <summary>Number of trips created at or after <paramref name="since"/>.</summary>
        Task<int> GetTripsCreatedSinceAsync(
            DateTimeOffset since,
            CancellationToken cancellationToken = default);

        /// <summary>Number of reviews in every <see cref="ReviewStatus"/>.</summary>
        Task<IReadOnlyDictionary<ReviewStatus, int>> GetReviewsByStatusAsync(
            CancellationToken cancellationToken = default);

        /// <summary>Number of reviews created at or after <paramref name="since"/>.</summary>
        Task<int> GetReviewsCreatedSinceAsync(
            DateTimeOffset since,
            CancellationToken cancellationToken = default);

        /// <summary>Number of place suggestions in every <see cref="SuggestionStatus"/>.</summary>
        Task<IReadOnlyDictionary<SuggestionStatus, int>> GetSuggestionsByStatusAsync(
            CancellationToken cancellationToken = default);

        /// <summary>Number of reports in every <see cref="ReportStatus"/>.</summary>
        Task<IReadOnlyDictionary<ReportStatus, int>> GetReportsByStatusAsync(
            CancellationToken cancellationToken = default);

        /// <summary>Number of reports filed at or after <paramref name="since"/>.</summary>
        Task<int> GetReportsCreatedSinceAsync(
            DateTimeOffset since,
            CancellationToken cancellationToken = default);
    }

}
