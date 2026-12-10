
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Catalog.Queries.GetDestinationRelatedInformation;

/// <summary>Retrieves related information for a published destination.</summary>
public sealed record GetDestinationRelatedInformationQuery(Guid DestinationId)
    : IQuery<DestinationRelatedInformationResponse>;
