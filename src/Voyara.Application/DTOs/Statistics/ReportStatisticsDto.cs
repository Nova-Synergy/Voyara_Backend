using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Voyara.Domain.Enums;

namespace Voyara.Application.DTOs.Statistics
{
    /// <summary>Moderation report counts for the admin dashboard. Each report record is counted once.</summary>
    /// <param name="Total">All reports.</param>
    /// <param name="ByStatus">Reports per status (Reported, Investigation, ActionTaken, Resolved).</param>
    /// <param name="NewLast30Days">Reports filed in the last 30 days.</param>
    public sealed record ReportStatisticsDto(
        int Total,
        IReadOnlyDictionary<ReportStatus, int> ByStatus,
        int NewLast30Days);
}
