
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Catalog.Queries.GetDestinationImages;

/// <summary>Retrieves the ordered gallery of a published destination.</summary>
public sealed record GetDestinationImagesQuery(Guid DestinationId)
    : IQuery<IReadOnlyList<DestinationImageResponse>>;
