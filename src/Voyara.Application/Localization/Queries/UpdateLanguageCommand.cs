using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Localization.Commands.UpdateLanguage;

/// <summary>Changes the name and writing direction of a language; the code never changes. Admin only.</summary>
/// <param name="Code">Code of the language to change.</param>
/// <param name="Name">New display name.</param>
/// <param name="IsRtl">Whether the language is written right-to-left.</param>
[AuthorizeRequest(Roles.Admin)]
public sealed record UpdateLanguageCommand(
    string Code,
    string Name,
    bool IsRtl) : ICommand;
