using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Localization.Commands.SetDestinationTranslation;

/// <summary>Adds the translation of a destination, or replaces it when the language already has one. Admin only.</summary>
/// <param name="DestinationId">Identifier of the destination.</param>
/// <param name="LanguageCode">Code of a supported language.</param>
/// <param name="Name">Localized name.</param>
/// <param name="Description">Localized description.</param>
/// <param name="CultureNotes">Localized cultural tips.</param>
[AuthorizeRequest(Roles.Admin)]
public sealed record SetDestinationTranslationCommand(
    Guid DestinationId,
    string LanguageCode,
    string Name,
    string? Description,
    string? CultureNotes) : ICommand;
