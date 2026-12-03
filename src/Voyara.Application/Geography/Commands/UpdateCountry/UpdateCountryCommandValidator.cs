using FluentValidation;

namespace Voyara.Application.Geography.Commands.UpdateCountry;

/// <summary>Validates <see cref="UpdateCountryCommand"/>.</summary>
public sealed class UpdateCountryCommandValidator : AbstractValidator<UpdateCountryCommand>
{
    public UpdateCountryCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0);

        RuleFor(x => x.DefaultCurrency)
            .NotEmpty()
            .Must(code => !string.IsNullOrWhiteSpace(code) && code.Trim().Length == 3 && code.Trim().All(char.IsAsciiLetter))
            .WithMessage("DefaultCurrency must be a 3-letter ISO 4217 code.");

        RuleFor(x => x.TimeZone)
            .NotEmpty()
            .MaximumLength(64);
    }
}
