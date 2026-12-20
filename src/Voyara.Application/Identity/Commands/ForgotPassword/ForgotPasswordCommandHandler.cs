using MediatR;
using Voyara.Application.Abstractions.Identity;
using Voyara.Domain.Repositories.Identity;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Identity.Commands.ForgotPassword;

/// <summary>
/// Creates a reset token and queues the reset e-mail for an active account. For an unknown or deactivated
/// address nothing is sent but the result is identical, so account existence is never disclosed.
/// </summary>
public sealed class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand, Result>
{
    private static readonly Error Unavailable = Error.Failure(
        "Auth.PasswordResetUnavailable",
        "Password reset e-mail is temporarily unavailable. Please try again later.");

    private readonly IUserRepository _userRepository;
    private readonly IPasswordResetTokenService _tokenService;
    private readonly IPasswordResetMailer _mailer;

    /// <summary>Creates the handler.</summary>
    public ForgotPasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordResetTokenService tokenService,
        IPasswordResetMailer mailer)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _mailer = mailer;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        // Same answer for every address (the setting does not depend on who asks), so this reports a broken
        // deployment without leaking anything about accounts.
        if (!_mailer.IsConfigured)
        {
            return Result.Failure(Unavailable);
        }

        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);

        if (user is not null && user.IsActive)
        {
            var token = _tokenService.Create(user);
            _mailer.QueueResetLink(user.Email, user.FullName, token);
        }

        return Result.Success();
    }
}
