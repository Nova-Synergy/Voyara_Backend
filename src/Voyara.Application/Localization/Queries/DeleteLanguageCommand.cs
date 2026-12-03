using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Localization.Commands.DeleteLanguage;

/// <summary>Removes a language that is neither the default one nor in use. Admin only.</summary>
/// <param name="Code">Code of the language to remove.</param>
[AuthorizeRequest(Roles.Admin)]
public sealed record DeleteLanguageCommand(string Code) : ICommand;
