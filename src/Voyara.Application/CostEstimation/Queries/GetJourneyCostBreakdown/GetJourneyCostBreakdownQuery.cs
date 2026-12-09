using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.CostEstimation.Queries.GetJourneyCostBreakdown;

/// <summary>
/// Query to retrieve a comprehensive cost breakdown and itemized estimates for a journey.
/// </summary>
/// <param name="JourneyId">The unique identifier of the journey.</param>
/// <param name="Currency">Target ISO currency code; when omitted, the stored estimate keeps its currency and new calculations use USD.</param>
public sealed record GetJourneyCostBreakdownQuery(
    Guid JourneyId,
    string? Currency = null) : IQuery<JourneyCostBreakdownResponse>;
