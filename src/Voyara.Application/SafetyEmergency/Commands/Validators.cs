using FluentValidation;
using Voyara.Domain.Entities.LocalInfo;

namespace Voyara.Application.SafetyEmergency.Commands;

internal static class SafetyRules
{
    public const int MaxTitleLength = 200;
    public const int MaxStepLength = 1000;
    public const int MaxSteps = 50;
    public const int MaxAddressLength = 500;
    public const string PhonePattern = @"^\+?\d[\d ()\-]{1,28}$";
    public const string CountryCodePattern = "^[A-Za-z]{2}$";

    public static void Steps<T>(this IRuleBuilder<T, IReadOnlyList<string>> rule)
    {
        rule.NotNull()
            .Must(s => s is { Count: > 0 }).WithMessage("A safety guide must contain at least one step.")
            .Must(s => s is null || s.Count <= MaxSteps).WithMessage($"A safety guide cannot have more than {MaxSteps} steps.");
        rule.ForEach(step => step.NotEmpty().MaximumLength(MaxStepLength));
    }

    public static IRuleBuilderOptions<T, string> Phone<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(EmergencyContact.MaxPhoneNumberLength)
            .Matches(PhonePattern).WithMessage("The phone number is not valid.");
}

/// <summary>Validates <see cref="CreateSafetyGuideCommand"/>.</summary>
public sealed class CreateSafetyGuideCommandValidator : AbstractValidator<CreateSafetyGuideCommand>
{
    /// <summary>Creates the validator.</summary>
    public CreateSafetyGuideCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(SafetyRules.MaxTitleLength);
        RuleFor(x => x.Steps).Steps();
    }
}

/// <summary>Validates <see cref="UpdateSafetyGuideCommand"/>.</summary>
public sealed class UpdateSafetyGuideCommandValidator : AbstractValidator<UpdateSafetyGuideCommand>
{
    /// <summary>Creates the validator.</summary>
    public UpdateSafetyGuideCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(SafetyRules.MaxTitleLength);
        RuleFor(x => x.Steps).Steps();
    }
}

/// <summary>Validates <see cref="DeleteSafetyGuideCommand"/>.</summary>
public sealed class DeleteSafetyGuideCommandValidator : AbstractValidator<DeleteSafetyGuideCommand>
{
    /// <summary>Creates the validator.</summary>
    public DeleteSafetyGuideCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

/// <summary>Validates <see cref="CreateEmbassyContactCommand"/>.</summary>
public sealed class CreateEmbassyContactCommandValidator : AbstractValidator<CreateEmbassyContactCommand>
{
    /// <summary>Creates the validator.</summary>
    public CreateEmbassyContactCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(EmergencyContact.MaxNameLength);
        RuleFor(x => x.HostCountryCode).NotEmpty().Matches(SafetyRules.CountryCodePattern)
            .WithMessage("The host country code must be two English letters.");
        RuleFor(x => x.RepresentedNationalityCode).NotEmpty().Matches(SafetyRules.CountryCodePattern)
            .WithMessage("The represented nationality code must be two English letters.");
        RuleFor(x => x.PhoneNumber).Phone();
        RuleFor(x => x.Address).MaximumLength(SafetyRules.MaxAddressLength);
    }
}

/// <summary>Validates <see cref="UpdateEmbassyContactCommand"/>.</summary>
public sealed class UpdateEmbassyContactCommandValidator : AbstractValidator<UpdateEmbassyContactCommand>
{
    /// <summary>Creates the validator.</summary>
    public UpdateEmbassyContactCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(EmergencyContact.MaxNameLength);
        RuleFor(x => x.PhoneNumber).Phone();
        RuleFor(x => x.Address).MaximumLength(SafetyRules.MaxAddressLength);
    }
}

/// <summary>Validates <see cref="DeleteEmbassyContactCommand"/>.</summary>
public sealed class DeleteEmbassyContactCommandValidator : AbstractValidator<DeleteEmbassyContactCommand>
{
    /// <summary>Creates the validator.</summary>
    public DeleteEmbassyContactCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

/// <summary>Validates <see cref="CreateEmergencyContactCommand"/>.</summary>
public sealed class CreateEmergencyContactCommandValidator : AbstractValidator<CreateEmergencyContactCommand>
{
    /// <summary>Creates the validator.</summary>
    public CreateEmergencyContactCommandValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.ScopeType).IsInEnum();
        RuleFor(x => x.ScopeId).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(EmergencyContact.MaxNameLength);
        RuleFor(x => x.PhoneNumber).Phone();
        RuleFor(x => x.Notes).MaximumLength(EmergencyContact.MaxNotesLength);
    }
}

/// <summary>Validates <see cref="UpdateEmergencyContactCommand"/>.</summary>
public sealed class UpdateEmergencyContactCommandValidator : AbstractValidator<UpdateEmergencyContactCommand>
{
    /// <summary>Creates the validator.</summary>
    public UpdateEmergencyContactCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(EmergencyContact.MaxNameLength);
        RuleFor(x => x.PhoneNumber).Phone();
        RuleFor(x => x.Notes).MaximumLength(EmergencyContact.MaxNotesLength);
    }
}

/// <summary>Validates <see cref="DeleteEmergencyContactCommand"/>.</summary>
public sealed class DeleteEmergencyContactCommandValidator : AbstractValidator<DeleteEmergencyContactCommand>
{
    /// <summary>Creates the validator.</summary>
    public DeleteEmergencyContactCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}
