using FluentValidation;
using Voyara.Application.OfflineInformation.Services;

namespace Voyara.Application.OfflineInformation.Queries.GenerateOfflinePackage;

/// <summary>Validates <see cref="GenerateOfflinePackageQuery"/>.</summary>
public sealed class GenerateOfflinePackageQueryValidator : AbstractValidator<GenerateOfflinePackageQuery>
{
    /// <summary>Creates the validator.</summary>
    public GenerateOfflinePackageQueryValidator()
    {
        RuleFor(x => x.DestinationIds)
            .NotEmpty()
            .WithMessage("At least one destination is required.");

        RuleFor(x => x.DestinationIds)
            .Must(ids => ids is null || ids.Distinct().Count() <= IOfflineContentService.MaxDestinations)
            .WithMessage("A package can contain at most 50 destinations.");
    }
}
