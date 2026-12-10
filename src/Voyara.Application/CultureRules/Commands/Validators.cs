using FluentValidation;
using Voyara.Domain.Entities.Culture_Rules;

namespace Voyara.Application.CultureRules.Commands;

internal static class RuleRules
{
    public static IRuleBuilderOptions<T, string> LanguageCode<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(LocalRuleTranslation.MaxLanguageCodeLength);

    public static IRuleBuilderOptions<T, string?> Source<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(LocalRule.MaxSourceLength);
}

/// <summary>Validates <see cref="CreateLocalRuleCommand"/>.</summary>
public sealed class CreateLocalRuleCommandValidator : AbstractValidator<CreateLocalRuleCommand>
{
    /// <summary>Creates the validator.</summary>
    public CreateLocalRuleCommandValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.ScopeType).IsInEnum();
        RuleFor(x => x.ScopeId).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Source).Source();
        RuleFor(x => x.Source).NotEmpty().When(x => x.IsOfficial)
            .WithMessage("An official rule must state its source.");
        RuleFor(x => x.LanguageCode).LanguageCode();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(LocalRuleTranslation.MaxTitleLength);
        RuleFor(x => x.Content).NotEmpty().MaximumLength(LocalRuleTranslation.MaxContentLength);
    }
}

/// <summary>Validates <see cref="UpdateLocalRuleCommand"/>.</summary>
public sealed class UpdateLocalRuleCommandValidator : AbstractValidator<UpdateLocalRuleCommand>
{
    /// <summary>Creates the validator.</summary>
    public UpdateLocalRuleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Source).Source();
        RuleFor(x => x.Source).NotEmpty().When(x => x.IsOfficial)
            .WithMessage("An official rule must state its source.");
    }
}

/// <summary>Validates <see cref="SetLocalRuleTranslationCommand"/>.</summary>
public sealed class SetLocalRuleTranslationCommandValidator : AbstractValidator<SetLocalRuleTranslationCommand>
{
    /// <summary>Creates the validator.</summary>
    public SetLocalRuleTranslationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.LanguageCode).LanguageCode();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(LocalRuleTranslation.MaxTitleLength);
        RuleFor(x => x.Content).NotEmpty().MaximumLength(LocalRuleTranslation.MaxContentLength);
    }
}

/// <summary>Validates <see cref="RemoveLocalRuleTranslationCommand"/>.</summary>
public sealed class RemoveLocalRuleTranslationCommandValidator : AbstractValidator<RemoveLocalRuleTranslationCommand>
{
    /// <summary>Creates the validator.</summary>
    public RemoveLocalRuleTranslationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.LanguageCode).LanguageCode();
    }
}

/// <summary>Validates <see cref="MarkLocalRuleReviewedCommand"/>.</summary>
public sealed class MarkLocalRuleReviewedCommandValidator : AbstractValidator<MarkLocalRuleReviewedCommand>
{
    /// <summary>Creates the validator.</summary>
    public MarkLocalRuleReviewedCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();
    }
}

/// <summary>Validates <see cref="DeleteLocalRuleCommand"/>.</summary>
public sealed class DeleteLocalRuleCommandValidator : AbstractValidator<DeleteLocalRuleCommand>
{
    /// <summary>Creates the validator.</summary>
    public DeleteLocalRuleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Kind).IsInEnum();
    }
}
