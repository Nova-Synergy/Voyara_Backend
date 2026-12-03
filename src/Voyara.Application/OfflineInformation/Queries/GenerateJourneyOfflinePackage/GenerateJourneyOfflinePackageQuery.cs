using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.OfflineInformation.Queries.GenerateJourneyOfflinePackage;

/// <summary>Generates an offline travel package for the destinations of a journey, with its itinerary.</summary>
/// <param name="JourneyId">The journey identifier.</param>
/// <param name="Languages">Preferred languages, best first; null uses the default language.</param>
/// <param name="Filter">What to keep; null keeps everything.</param>
public sealed record GenerateJourneyOfflinePackageQuery(
    Guid JourneyId,
    IReadOnlyList<string>? Languages = null,
    OfflineInfoFilter? Filter = null) : IQuery<OfflinePackageResponse>;
