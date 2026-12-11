using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Voyara.Domain.Enums;

namespace Voyara.Application.DTOs.Statistics
{
    /// <summary>Destination counts for the admin dashboard.</summary>
    /// <param name="Total">All destinations, whatever their status.</param>
    /// <param name="ByStatus">Destinations per status (Draft, Published, Archived).</param>
    /// <param name="NewLast30Days">Destinations created in the last 30 days.</param>
    /// <param name="ByCategory">Destinations per category code.</param>
    /// <param name="ByCityId">Destinations per city id.</param>
    public sealed record DestinationStatisticsDto(
        int Total,
        IReadOnlyDictionary<DestinationStatus, int> ByStatus,
        int NewLast30Days,
        IReadOnlyDictionary<string, int> ByCategory,
        IReadOnlyDictionary<Guid, int> ByCityId);

}
