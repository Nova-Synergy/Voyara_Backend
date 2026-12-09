using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Voyara.Application.Administration
{
    /// <summary>
    /// Shared settings of the admin statistics queries, so that the dashboard and the
    /// individual statistics always use the same window and cache policy.
    /// </summary>
    public static class StatisticsDefaults
    {
        /// <summary>Number of days that counts as "new". The <c>NewLast30Days</c> DTO properties assume this value.</summary>
        public const int NewDays = 30;

        /// <summary>How long a statistics response stays cached.</summary>
        public static readonly TimeSpan CacheExpiration = TimeSpan.FromMinutes(5);

        /// <summary>Cache tag shared by every statistics query.</summary>
        public const string CacheTag = "admin-statistics";

        /// <summary>Start of the "new" window for the given current time.</summary>
        public static DateTimeOffset Since(DateTimeOffset now) => now.AddDays(-NewDays);
    }
}
