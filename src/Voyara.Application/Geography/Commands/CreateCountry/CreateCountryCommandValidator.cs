using FluentValidation;

namespace Voyara.Application.Geography.Commands.CreateCountry;

/// <summary>Validates <see cref="CreateCountryCommand"/>.</summary>
public sealed class CreateCountryCommandValidator : AbstractValidator<CreateCountryCommand>
{
    public CreateCountryCommandValidator()
    {
        RuleFor(x => x.IsoCode)
            .NotEmpty()
            .Must(code => !string.IsNullOrWhiteSpace(code) && code.Trim().Length == 2 && code.Trim().All(char.IsAsciiLetter))
            .WithMessage("IsoCode must be a 2-letter ISO 3166-1 alpha-2 code.");

        RuleFor(x => x.DefaultCurrency)
            .NotEmpty()
            .Must(code => !string.IsNullOrWhiteSpace(code) && code.Trim().Length == 3 && code.Trim().All(char.IsAsciiLetter))
            .WithMessage("DefaultCurrency must be a 3-letter ISO 4217 code.");

        RuleFor(x => x.TimeZone)
            .NotEmpty()
            .MaximumLength(64);
    }
}
