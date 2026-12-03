using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Voyara.Application.DTOs.Statistics
{
    /// <summary>Consolidated admin dashboard statistics.</summary>
    /// <param name="Users">User statistics.</param>
    /// <param name="Destinations">Destination statistics.</param>
    /// <param name="Trips">Trip statistics.</param>
    /// <param name="Community">Community statistics.</param>
    /// <param name="Reports">Report statistics.</param>
    public sealed record DashboardStatisticsDto(
        UserStatisticsDto Users,
        DestinationStatisticsDto Destinations,
        TripStatisticsDto Trips,
        CommunityStatisticsDto Community,
        ReportStatisticsDto Reports);

}
