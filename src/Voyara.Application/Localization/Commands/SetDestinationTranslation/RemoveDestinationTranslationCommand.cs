using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Localization.Commands.RemoveDestinationTranslation;

/// <summary>Removes one translation of a destination; the last one cannot be removed. Admin only.</summary>
/// <param name="DestinationId">Identifier of the destination.</param>
/// <param name="LanguageCode">Language of the translation to remove.</param>
[AuthorizeRequest(Roles.Admin)]
public sealed record RemoveDestinationTranslationCommand(
    Guid DestinationId,
    string LanguageCode) : ICommand;
