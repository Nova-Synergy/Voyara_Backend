using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Localization.Queries.GetDestinationTranslationByLanguage;

/// <summary>
/// Gets the translation of a destination in exactly one language, without fallback, so an administrator
/// can tell whether it exists. Admin only.
/// </summary>
/// <param name="DestinationId">Identifier of the destination.</param>
/// <param name="LanguageCode">Language of the translation (any casing).</param>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetDestinationTranslationByLanguageQuery(Guid DestinationId, string LanguageCode)
    : IQuery<DestinationTranslationResponse>;
