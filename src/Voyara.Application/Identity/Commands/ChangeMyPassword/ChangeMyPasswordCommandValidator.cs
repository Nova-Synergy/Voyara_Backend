using FluentValidation;
using Voyara.Application.Identity.Commands.RegisterUser;

namespace Voyara.Application.Identity.Commands.ChangeMyPassword;

/// <summary>Validates <see cref="ChangeMyPasswordCommand"/>; the new password follows the registration rules.</summary>
public sealed class ChangeMyPasswordCommandValidator : AbstractValidator<ChangeMyPasswordCommand>
{
    /// <summary>Creates the validator.</summary>
    public ChangeMyPasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Current password is required.")
            .MaximumLength(RegisterUserCommandValidator.MaxPasswordLength);

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("New password is required.")
            .MinimumLength(6)
            .MaximumLength(RegisterUserCommandValidator.MaxPasswordLength)
            .Matches("[A-Z]").WithMessage("Password must contain an upper-case letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lower-case letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain a non-alphanumeric character.")
            .NotEqual(x => x.CurrentPassword).WithMessage("The new password must be different from the current one.");

        RuleFor(x => x.ConfirmNewPassword)
            .Equal(x => x.NewPassword).WithMessage("Passwords do not match.");
    }
}
