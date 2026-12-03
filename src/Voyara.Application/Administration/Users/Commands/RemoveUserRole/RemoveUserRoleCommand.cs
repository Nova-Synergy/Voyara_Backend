using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Administration.Users.Commands.RemoveUserRole;

/// <summary>Withdraws a role from a user (admin only, FR-UMG-04).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record RemoveUserRoleCommand(Guid UserId, string RoleName) : ICommand;
