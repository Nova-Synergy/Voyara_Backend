using FluentValidation;

namespace Voyara.Application.Localization.Commands.UpdateLanguage;

/// <summary>Validates language update requests.</summary>
public sealed class UpdateLanguageCommandValidator : AbstractValidator<UpdateLanguageCommand>
{
    /// <summary>Creates the validator.</summary>
    public UpdateLanguageCommandValidator()
    {
        RuleFor(x => x.Code)
            .Must(code => LanguageRules.IsValidCode(code))
            .WithMessage("Language code must look like 'en', 'ar' or 'pt-br'.");

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(LanguageRules.MaxLanguageNameLength);
    }
}
