using FluentValidation;

namespace Voyara.Application.Localization.Commands.RemoveDestinationTranslation;

/// <summary>Validates translation removal requests.</summary>
public sealed class RemoveDestinationTranslationCommandValidator
    : AbstractValidator<RemoveDestinationTranslationCommand>
{
    /// <summary>Creates the validator.</summary>
    public RemoveDestinationTranslationCommandValidator()
    {
        RuleFor(x => x.DestinationId)
            .NotEmpty();

        RuleFor(x => x.LanguageCode)
            .Must(code => LanguageRules.IsValidCode(code))
            .WithMessage("Language code must look like 'en', 'ar' or 'pt-br'.");
    }
}
