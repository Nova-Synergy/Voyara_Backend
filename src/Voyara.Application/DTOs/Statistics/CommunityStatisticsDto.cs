using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Voyara.Domain.Enums;

namespace Voyara.Application.DTOs.Statistics
{
    /// <summary>Counts for the community modules (reviews and place suggestions) for the admin dashboard.</summary>
    /// <param name="ReviewsTotal">All reviews.</param>
    /// <param name="ReviewsByStatus">Reviews per moderation status.</param>
    /// <param name="ReviewsNewLast30Days">Reviews submitted in the last 30 days.</param>
    /// <param name="SuggestionsTotal">All place suggestions.</param>
    /// <param name="SuggestionsByStatus">Place suggestions per status.</param>
    public sealed record CommunityStatisticsDto(
        int ReviewsTotal,
        IReadOnlyDictionary<ReviewStatus, int> ReviewsByStatus,
        int ReviewsNewLast30Days,
        int SuggestionsTotal,
        IReadOnlyDictionary<SuggestionStatus, int> SuggestionsByStatus);

}
