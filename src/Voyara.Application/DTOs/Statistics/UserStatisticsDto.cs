using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Voyara.Application.DTOs.Statistics
{
    /// <summary>User counts for the admin dashboard.</summary>
    /// <param name="Total">All registered users.</param>
    /// <param name="Active">Users whose account is active.</param>
    /// <param name="Inactive">Users whose account is deactivated.</param>
    /// <param name="NewLast30Days">Users registered in the last 30 days.</param>
    /// <param name="ByRole">Users per role name (a user with several roles is counted once per role).</param>
    public sealed record UserStatisticsDto(
        int Total,
        int Active,
        int Inactive,
        int NewLast30Days,
        IReadOnlyDictionary<string, int> ByRole);

}
