using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Identity;
using Voyara.Domain.Repositories.Identity;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Identity.Commands.ChangeMyPassword;

/// <summary>Verifies the current password, stores the new hash and revokes all refresh tokens.</summary>
public sealed class ChangeMyPasswordCommandHandler : IRequestHandler<ChangeMyPasswordCommand, Result>
{
    private readonly ICurrentUser _currentUser;
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IDateTime _dateTime;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Creates the handler.</summary>
    public ChangeMyPasswordCommandHandler(
        ICurrentUser currentUser,
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IDateTime dateTime,
        IUnitOfWork unitOfWork)
    {
        _currentUser = currentUser;
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _dateTime = dateTime;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(ChangeMyPasswordCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userId)
        {
            return Result.Failure(Error.Unauthenticated("Authorization.Anonymous", "Authentication is required."));
        }

        var user = await _userRepository.GetByIdWithRefreshTokensAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result.Failure(Error.NotFound("User.NotFound", "The authenticated user no longer exists."));
        }

        if (!user.IsActive)
        {
            return Result.Failure(Error.Unauthenticated("Auth.AccountDeactivated", "This account is deactivated."));
        }

        // A validation error (400), not 401: the session is valid, only the typed password is wrong.
        if (_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash) == PasswordVerificationOutcome.Failed)
        {
            return Result.Failure(Error.Validation("Auth.InvalidCurrentPassword", "The current password is incorrect."));
        }

        user.ChangePassword(_passwordHasher.Hash(request.NewPassword), _dateTime.UtcNow);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Result.Failure(Error.Conflict(
                "Auth.PasswordChangeConflict",
                "Your account changed while saving. Please try again."));
        }

        return Result.Success();
    }
}
