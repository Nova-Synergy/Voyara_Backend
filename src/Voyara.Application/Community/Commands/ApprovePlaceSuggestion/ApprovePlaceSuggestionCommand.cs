using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Community.Commands.ApprovePlaceSuggestion;

/// <summary>Approves a pending place suggestion as an administrator.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record ApprovePlaceSuggestionCommand(Guid SuggestionId, string? Reason = null) : ICommand;
