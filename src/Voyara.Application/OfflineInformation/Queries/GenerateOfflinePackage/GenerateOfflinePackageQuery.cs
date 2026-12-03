using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.OfflineInformation.Queries.GenerateOfflinePackage;

/// <summary>Generates an offline travel package for a set of destinations.</summary>
/// <param name="DestinationIds">Destinations to include (1 to 50).</param>
/// <param name="Languages">Preferred languages, best first; null uses the default language.</param>
/// <param name="Filter">What to keep; null keeps everything.</param>
public sealed record GenerateOfflinePackageQuery(
    IReadOnlyList<Guid> DestinationIds,
    IReadOnlyList<string>? Languages = null,
    OfflineInfoFilter? Filter = null) : IQuery<OfflinePackageResponse>;
