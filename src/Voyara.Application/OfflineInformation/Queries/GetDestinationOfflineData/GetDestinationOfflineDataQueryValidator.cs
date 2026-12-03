using FluentValidation;

namespace Voyara.Application.OfflineInformation.Queries.GetDestinationOfflineData;

/// <summary>Validates <see cref="GetDestinationOfflineDataQuery"/>.</summary>
public sealed class GetDestinationOfflineDataQueryValidator : AbstractValidator<GetDestinationOfflineDataQuery>
{
    /// <summary>Creates the validator.</summary>
    public GetDestinationOfflineDataQueryValidator()
    {
        RuleFor(x => x.DestinationId)
            .NotEmpty()
            .WithMessage("Destination ID is required.");
    }
}
