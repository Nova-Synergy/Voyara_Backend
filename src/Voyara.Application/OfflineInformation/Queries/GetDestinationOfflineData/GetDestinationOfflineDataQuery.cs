using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.OfflineInformation.Queries.GetDestinationOfflineData;

/// <summary>Gets everything needed to use one published destination without a connection.</summary>
/// <param name="DestinationId">The destination identifier.</param>
/// <param name="Languages">Preferred languages, best first; null uses the default language.</param>
/// <param name="Filter">What to keep (rules and transport sections apply); null keeps everything.</param>
public sealed record GetDestinationOfflineDataQuery(
    Guid DestinationId,
    IReadOnlyList<string>? Languages = null,
    OfflineInfoFilter? Filter = null) : IQuery<DestinationOfflineDataResponse>;
