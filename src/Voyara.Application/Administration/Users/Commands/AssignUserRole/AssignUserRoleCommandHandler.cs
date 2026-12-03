using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Authorization;
using Voyara.Domain.Repositories.Moderation;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Users.Commands.AssignUserRole;

/// <summary>
/// Validates the requested role against the existing roles, enforces that only an Admin can grant the Admin
/// role, and uses <c>User.AssignRole</c>. Granting a role the user already holds is a no-op in the domain,
/// so it succeeds without writing an audit entry.
/// </summary>
public sealed class AssignUserRoleCommandHandler : IRequestHandler<AssignUserRoleCommand, Result>
{
    private readonly IAdminUserStore _users;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public AssignUserRoleCommandHandler(
        IAdminUserStore users,
        IAuditLogRepository auditLogs,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _users = users;
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(AssignUserRoleCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } adminId)
        {
            return Result.Failure(UserErrors.NotAuthenticated);
        }

        var user = await _users.GetUserForUpdateAsync(request.UserId, cancellationToken);
        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound);
        }

        var role = await _users.FindRoleByNameAsync(request.RoleName.Trim(), cancellationToken);
        if (role is null)
        {
            return Result.Failure(UserErrors.RoleNotFound);
        }

        if (string.Equals(role.Name, Roles.Admin, StringComparison.OrdinalIgnoreCase)
            && !_currentUser.IsInRole(Roles.Admin))
        {
            return Result.Failure(UserErrors.AdminRoleRequiresAdmin);
        }

        if (user.HasRole(role.Name))
        {
            return Result.Success();
        }

        var assign = UserDomainCall.Execute(() => user.AssignRole(role));
        if (assign.IsFailure)
        {
            return assign;
        }

        var audit = UserAudit.Create(adminId, "User.RoleAssigned", user.Id, new { Role = role.Name });
        if (audit.IsFailure)
        {
            return Result.Failure(audit.Error);
        }

        _auditLogs.Add(audit.Value);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
