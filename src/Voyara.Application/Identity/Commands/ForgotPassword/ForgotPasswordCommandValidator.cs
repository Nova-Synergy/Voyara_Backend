using FluentValidation;

namespace Voyara.Application.Identity.Commands.ForgotPassword;

/// <summary>Validates <see cref="ForgotPasswordCommand"/>.</summary>
public sealed class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    /// <summary>Creates the validator.</summary>
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("E-mail address is required.")
            .MaximumLength(254)
            .EmailAddress().WithMessage("E-mail address is not valid.");
    }
}
