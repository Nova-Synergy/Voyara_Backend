using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Authorization;
using Voyara.Domain.Repositories.Moderation;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Users.Commands.DeactivateUser;

/// <summary>
/// Enforces the SRS rules that an admin cannot deactivate their own account and that the last active Admin
/// cannot be deactivated, then calls <c>User.Deactivate</c>, which also revokes every refresh token.
/// </summary>
public sealed class DeactivateUserCommandHandler : IRequestHandler<DeactivateUserCommand, Result>
{
    private readonly IAdminUserStore _users;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTime _dateTime;
    private readonly IUnitOfWork _unitOfWork;

    public DeactivateUserCommandHandler(
        IAdminUserStore users,
        IAuditLogRepository auditLogs,
        ICurrentUser currentUser,
        IDateTime dateTime,
        IUnitOfWork unitOfWork)
    {
        _users = users;
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _dateTime = dateTime;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeactivateUserCommand request, CancellationToken cancellationToken)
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

        if (user.Id == adminId)
        {
            return Result.Failure(UserErrors.CannotDeactivateSelf);
        }

        if (user.IsActive
            && user.HasRole(Roles.Admin)
            && !await _users.AnyOtherActiveUserInRoleAsync(Roles.Admin, user.Id, cancellationToken))
        {
            return Result.Failure(UserErrors.LastAdmin);
        }

        var deactivate = UserDomainCall.Execute(() => user.Deactivate(_dateTime.UtcNow));
        if (deactivate.IsFailure)
        {
            return deactivate;
        }

        var audit = UserAudit.Create(adminId, "User.Deactivated", user.Id);
        if (audit.IsFailure)
        {
            return Result.Failure(audit.Error);
        }

        _auditLogs.Add(audit.Value);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
