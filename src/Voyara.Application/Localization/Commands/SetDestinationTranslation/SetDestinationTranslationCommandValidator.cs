using FluentValidation;

namespace Voyara.Application.Localization.Commands.SetDestinationTranslation;

/// <summary>Validates translation changes against the limits of the Domain model.</summary>
public sealed class SetDestinationTranslationCommandValidator
    : AbstractValidator<SetDestinationTranslationCommand>
{
    /// <summary>Creates the validator.</summary>
    public SetDestinationTranslationCommandValidator()
    {
        RuleFor(x => x.DestinationId)
            .NotEmpty();

        RuleFor(x => x.LanguageCode)
            .Must(code => LanguageRules.IsValidCode(code))
            .WithMessage("Language code must look like 'en', 'ar' or 'pt-br'.");

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(LanguageRules.MaxTranslationNameLength);

        RuleFor(x => x.Description)
            .MaximumLength(LanguageRules.MaxTranslationTextLength);

        RuleFor(x => x.CultureNotes)
            .MaximumLength(LanguageRules.MaxTranslationTextLength);
    }
}
