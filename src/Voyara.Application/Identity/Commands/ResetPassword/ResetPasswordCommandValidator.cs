using FluentValidation;
using Voyara.Application.Identity.Commands.RegisterUser;

namespace Voyara.Application.Identity.Commands.ResetPassword;

/// <summary>Validates <see cref="ResetPasswordCommand"/>; the password rules are the same as for registration.</summary>
public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    /// <summary>Longest accepted reset token (real tokens are about 100 characters).</summary>
    public const int MaxTokenLength = 512;

    /// <summary>Creates the validator.</summary>
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Reset token is required.")
            .MaximumLength(MaxTokenLength);

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("New password is required.")
            .MinimumLength(6)
            .MaximumLength(RegisterUserCommandValidator.MaxPasswordLength)
            .Matches("[A-Z]").WithMessage("Password must contain an upper-case letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lower-case letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain a non-alphanumeric character.");
    }
}
