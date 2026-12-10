using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Community.Commands.RejectPlaceSuggestion;

/// <summary>Rejects a pending place suggestion as an administrator.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record RejectPlaceSuggestionCommand(Guid SuggestionId, string Reason) : ICommand;
