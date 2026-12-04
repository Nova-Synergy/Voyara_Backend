using FluentValidation;

namespace Voyara.Application.OfflineInformation.Queries.GenerateJourneyOfflinePackage;

/// <summary>Validates <see cref="GenerateJourneyOfflinePackageQuery"/>.</summary>
public sealed class GenerateJourneyOfflinePackageQueryValidator : AbstractValidator<GenerateJourneyOfflinePackageQuery>
{
    /// <summary>Creates the validator.</summary>
    public GenerateJourneyOfflinePackageQueryValidator()
    {
        RuleFor(x => x.JourneyId)
            .NotEmpty()
            .WithMessage("Journey ID is required.");
    }
}
