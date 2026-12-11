using FluentValidation;
using Voyara.Application.Catalog.Queries.GetMapDestinations;

namespace Voyara.Application.Catalog.Queries.GetNearbyDestinations;

/// <summary>Validates nearby queries.</summary>
public sealed class GetNearbyDestinationsQueryValidator : AbstractValidator<GetNearbyDestinationsQuery>
{
    /// <summary>Creates the validator.</summary>
    public GetNearbyDestinationsQueryValidator()
    {
        RuleFor(q => q.Latitude).InclusiveBetween(-90d, 90d);
        RuleFor(q => q.Longitude).InclusiveBetween(-180d, 180d);
        RuleFor(q => q.RadiusKm).GreaterThan(0d).LessThanOrEqualTo(GetNearbyDestinationsQuery.MaxRadiusKm);
        RuleFor(q => q.MinRating!.Value).InclusiveBetween(0d, 5d).When(q => q.MinRating.HasValue);
        RuleFor(q => q.CityId!.Value).GreaterThan(0).When(q => q.CityId.HasValue);
        RuleFor(q => q.Limit).InclusiveBetween(1, GetMapDestinationsQuery.MaxLimit);
    }
}
