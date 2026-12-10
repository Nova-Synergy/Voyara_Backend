using FluentValidation;

namespace Voyara.Application.Catalog.Queries.GetMapDestinations;

/// <summary>Validates map viewport queries.</summary>
public sealed class GetMapDestinationsQueryValidator : AbstractValidator<GetMapDestinationsQuery>
{
    /// <summary>Creates the validator.</summary>
    public GetMapDestinationsQueryValidator()
    {
        RuleFor(q => q.MinLatitude).InclusiveBetween(-90d, 90d);
        RuleFor(q => q.MaxLatitude).InclusiveBetween(-90d, 90d);
        RuleFor(q => q.MinLongitude).InclusiveBetween(-180d, 180d);
        RuleFor(q => q.MaxLongitude).InclusiveBetween(-180d, 180d);
        RuleFor(q => q).Must(q => q.MinLatitude <= q.MaxLatitude)
            .WithMessage("MinLatitude must not be greater than MaxLatitude.");
        RuleFor(q => q.MinRating!.Value).InclusiveBetween(0d, 5d).When(q => q.MinRating.HasValue);
        RuleFor(q => q.CityId!.Value).GreaterThan(0).When(q => q.CityId.HasValue);
        RuleFor(q => q.Limit).InclusiveBetween(1, GetMapDestinationsQuery.MaxLimit);
    }
}
