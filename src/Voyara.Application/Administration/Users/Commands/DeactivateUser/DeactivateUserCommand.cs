using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Administration.Users.Commands.DeactivateUser;

/// <summary>Deactivates an account and revokes its refresh tokens (admin only, FR-UMG-03).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record DeactivateUserCommand(Guid UserId) : ICommand;
