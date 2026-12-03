using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Administration.Users.Commands.AssignUserRole;

/// <summary>Grants an existing role to a user (admin only, FR-UMG-04).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record AssignUserRoleCommand(Guid UserId, string RoleName) : ICommand;
