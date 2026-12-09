using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Voyara.Domain.Enums;

namespace Voyara.Application.DTOs.Statistics
{
    /// <summary>Trip counts for the admin dashboard.</summary>
    /// <param name="Total">All trips.</param>
    /// <param name="ByStatus">Trips per stored status (Draft, Upcoming, Ongoing, Completed, Cancelled).</param>
    /// <param name="NewLast30Days">Trips created in the last 30 days.</param>
    public sealed record TripStatisticsDto(
        int Total,
        IReadOnlyDictionary<TripStatus, int> ByStatus,
        int NewLast30Days);
}
