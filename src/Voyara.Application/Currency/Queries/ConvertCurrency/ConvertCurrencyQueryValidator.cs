using FluentValidation;

namespace Voyara.Application.Currency.Queries.ConvertCurrency;

/// <summary>Validates conversion requests.</summary>
public sealed class ConvertCurrencyQueryValidator : AbstractValidator<ConvertCurrencyQuery>
{
    private const decimal MaxAmount = 1_000_000_000_000m;

    /// <summary>Creates the validator.</summary>
    public ConvertCurrencyQueryValidator()
    {
        RuleFor(x => x.Amount)
            .InclusiveBetween(0m, MaxAmount)
            .WithMessage("Amount must be between 0 and 1,000,000,000,000.");

        RuleFor(x => x.From)
            .Must(code => CurrencyCodes.IsWellFormed(code))
            .WithMessage("Source currency must be a 3-letter ISO code.");

        RuleFor(x => x.To)
            .Must(code => CurrencyCodes.IsWellFormed(code))
            .WithMessage("Target currency must be a 3-letter ISO code.");
    }
}
