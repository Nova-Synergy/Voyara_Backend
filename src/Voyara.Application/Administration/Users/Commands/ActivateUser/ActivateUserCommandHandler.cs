using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Domain.Repositories.Moderation;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Users.Commands.ActivateUser;

public sealed class ActivateUserCommandHandler : IRequestHandler<ActivateUserCommand, Result>
{
    private readonly IAdminUserStore _users;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public ActivateUserCommandHandler(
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

    public async Task<Result> Handle(ActivateUserCommand request, CancellationToken cancellationToken)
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

        var activate = UserDomainCall.Execute(user.Activate);
        if (activate.IsFailure)
        {
            return activate;
        }

        var audit = UserAudit.Create(adminId, "User.Activated", user.Id);
        if (audit.IsFailure)
        {
            return Result.Failure(audit.Error);
        }

        _auditLogs.Add(audit.Value);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
