using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Authorization;
using Voyara.Domain.Repositories.Moderation;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Users.Commands.RemoveUserRole;

/// <summary>
/// Validates the requested role against the existing roles, enforces that the last active Admin cannot lose
/// the Admin role, and uses <c>User.RemoveRole</c>. Withdrawing a role the user does not hold is a no-op in
/// the domain, so it succeeds without writing an audit entry.
/// </summary>
public sealed class RemoveUserRoleCommandHandler : IRequestHandler<RemoveUserRoleCommand, Result>
{
    private readonly IAdminUserStore _users;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public RemoveUserRoleCommandHandler(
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

    public async Task<Result> Handle(RemoveUserRoleCommand request, CancellationToken cancellationToken)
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

        if (!user.HasRole(role.Name))
        {
            return Result.Success();
        }

        if (string.Equals(role.Name, Roles.Admin, StringComparison.OrdinalIgnoreCase)
            && user.IsActive
            && !await _users.AnyOtherActiveUserInRoleAsync(Roles.Admin, user.Id, cancellationToken))
        {
            return Result.Failure(UserErrors.LastAdmin);
        }

        var remove = UserDomainCall.Execute(() => user.RemoveRole(role));
        if (remove.IsFailure)
        {
            return remove;
        }

        var audit = UserAudit.Create(adminId, "User.RoleRemoved", user.Id, new { Role = role.Name });
        if (audit.IsFailure)
        {
            return Result.Failure(audit.Error);
        }

        _auditLogs.Add(audit.Value);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
