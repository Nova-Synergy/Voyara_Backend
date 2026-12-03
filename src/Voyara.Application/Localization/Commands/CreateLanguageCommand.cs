using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Localization.Commands.CreateLanguage;

/// <summary>Adds a supported language and returns its code. Admin only.</summary>
/// <param name="Code">Language code such as en, ar or pt-br.</param>
/// <param name="Name">Display name.</param>
/// <param name="IsRtl">Whether the language is written right-to-left.</param>
[AuthorizeRequest(Roles.Admin)]
public sealed record CreateLanguageCommand(
    string Code,
    string Name,
    bool IsRtl) : ICommand<string>;
