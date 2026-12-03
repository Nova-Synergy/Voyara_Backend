using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Localization.Queries.GetDestinationTranslations;

/// <summary>Gets all translations of a destination ordered by language code. Admin only.</summary>
/// <param name="DestinationId">Identifier of the destination.</param>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetDestinationTranslationsQuery(Guid DestinationId)
    : IQuery<IReadOnlyList<DestinationTranslationResponse>>;
