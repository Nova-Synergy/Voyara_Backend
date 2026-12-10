using FluentValidation;

namespace Voyara.Application.Currency.Queries.GetExchangeRate;

/// <summary>Validates exchange rate requests.</summary>
public sealed class GetExchangeRateQueryValidator : AbstractValidator<GetExchangeRateQuery>
{
    /// <summary>Creates the validator.</summary>
    public GetExchangeRateQueryValidator()
    {
        RuleFor(x => x.From)
            .Must(code => CurrencyCodes.IsWellFormed(code))
            .WithMessage("Source currency must be a 3-letter ISO code.");

        RuleFor(x => x.To)
            .Must(code => CurrencyCodes.IsWellFormed(code))
            .WithMessage("Target currency must be a 3-letter ISO code.");
    }
}
