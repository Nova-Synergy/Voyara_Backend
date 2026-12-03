using FluentValidation;

namespace Voyara.Application.Localization.Commands.CreateLanguage;

/// <summary>Validates language creation requests.</summary>
public sealed class CreateLanguageCommandValidator
    : AbstractValidator<CreateLanguageCommand>
{
    /// <summary>Creates the validator.</summary>
    public CreateLanguageCommandValidator()
    {
        RuleFor(x => x.Code)
            .Must(code => LanguageRules.IsValidCode(code))
            .WithMessage("Language code must look like 'en', 'ar' or 'pt-br'.");

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(LanguageRules.MaxLanguageNameLength);
    }
}
