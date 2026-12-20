using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Identity;
using Voyara.Domain.Repositories.Identity;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Identity.Commands.ResetPassword;

/// <summary>
/// Verifies the reset token and replaces the password hash. Every kind of token problem (malformed, tampered,
/// expired, already used, unknown or deactivated account) gets the same answer.
/// </summary>
public sealed class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, Result>
{
    private static readonly Error InvalidToken = Error.Validation(
        "Auth.InvalidResetToken",
        "This password reset link is invalid or has expired. Please request a new one.");

    private readonly IUserRepository _userRepository;
    private readonly IPasswordResetTokenService _tokenService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IDateTime _dateTime;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Creates the handler.</summary>
    public ResetPasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordResetTokenService tokenService,
        IPasswordHasher passwordHasher,
        IDateTime dateTime,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _passwordHasher = passwordHasher;
        _dateTime = dateTime;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var userId = _tokenService.TryGetUserId(request.Token);
        if (userId is null)
        {
            return Result.Failure(InvalidToken);
        }

        // Loaded with its refresh tokens so that ChangePassword can end every other session.
        var user = await _userRepository.GetByIdWithRefreshTokensAsync(userId.Value, cancellationToken);
        if (user is null || !user.IsActive || !_tokenService.IsValidFor(request.Token, user))
        {
            return Result.Failure(InvalidToken);
        }

        // The new hash changes the value the token is bound to, which is what makes the token single-use.
        user.ChangePassword(_passwordHasher.Hash(request.NewPassword), _dateTime.UtcNow);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // A parallel request (for example a second click) already used the token or rotated a session.
            return Result.Failure(InvalidToken);
        }

        return Result.Success();
    }
}
