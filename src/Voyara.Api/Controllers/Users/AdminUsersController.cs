using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.Users;
using Voyara.Application.Administration.Users.Commands.ActivateUser;
using Voyara.Application.Administration.Users.Commands.AssignUserRole;
using Voyara.Application.Administration.Users.Commands.DeactivateUser;
using Voyara.Application.Administration.Users.Commands.RemoveUserRole;
using Voyara.Application.Administration.Users.Queries.GetUserDetails;
using Voyara.Application.Administration.Users.Queries.GetUsers;

namespace Voyara.Api.Controllers.Users
{
    /// <summary>Admin user management (F-31, UC-06).</summary>
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [Route("api/v1/admin/users")]
    public sealed class AdminUsersController : BaseApiController
    {
        /// <summary>Lists users with optional search by name or e-mail and filters by role, status, nationality and registration date.</summary>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> List(
            [FromQuery] string? search,
            [FromQuery] string? role,
            [FromQuery] bool? isActive,
            [FromQuery] string? nationality,
            [FromQuery] DateTimeOffset? createdFrom,
            [FromQuery] DateTimeOffset? createdTo,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default)
            => HandleResult(await Sender.Send(
                new GetUsersQuery(search, role, isActive, nationality, createdFrom, createdTo, page, pageSize),
                cancellationToken));

        /// <summary>Profile details of one user.</summary>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetUserDetailsQuery(id), cancellationToken));

        /// <summary>Activates a deactivated account.</summary>
        [HttpPost("{id:guid}/activate")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new ActivateUserCommand(id), cancellationToken));

        /// <summary>Deactivates an account and revokes its refresh tokens.</summary>
        [HttpPost("{id:guid}/deactivate")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new DeactivateUserCommand(id), cancellationToken));

        /// <summary>Grants an existing role to the user.</summary>
        [HttpPost("{id:guid}/roles")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> AssignRole(
            Guid id,
            [FromBody] AssignUserRoleRequest request,
            CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new AssignUserRoleCommand(id, request.RoleName), cancellationToken));

        /// <summary>Withdraws a role from the user.</summary>
        [HttpDelete("{id:guid}/roles/{roleName}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> RemoveRole(Guid id, string roleName, CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new RemoveUserRoleCommand(id, roleName), cancellationToken));
    }

}
