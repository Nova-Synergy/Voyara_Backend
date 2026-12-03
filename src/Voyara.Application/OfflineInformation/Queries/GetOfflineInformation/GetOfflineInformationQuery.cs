using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.OfflineInformation.Queries.GetOfflineInformation;

/// <summary>Gets the offline information that does not depend on a destination: safety guides, embassies, articles.</summary>
/// <param name="Filter">What to keep; null keeps everything.</param>
public sealed record GetOfflineInformationQuery(OfflineInfoFilter? Filter = null) : IQuery<OfflineInformationResponse>;
