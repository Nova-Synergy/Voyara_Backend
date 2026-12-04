using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Administration.Users.Commands.ActivateUser;

/// <summary>Activates a deactivated account (admin only, FR-UMG-03).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record ActivateUserCommand(Guid UserId) : ICommand;
