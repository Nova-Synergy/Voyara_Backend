using FluentValidation;

namespace Voyara.Application.Places.Queries.GetNearbyPlaces;

/// <summary>Validates the position, radius and categories of a nearby search.</summary>
public sealed class GetNearbyPlacesQueryValidator : AbstractValidator<GetNearbyPlacesQuery>
{
    /// <summary>Largest radius a single search may cover.</summary>
    public const double MaxRadiusKm = 10;

    public GetNearbyPlacesQueryValidator()
    {
        RuleFor(query => query.Latitude).InclusiveBetween(-90, 90);
        RuleFor(query => query.Longitude).InclusiveBetween(-180, 180);
        RuleFor(query => query.RadiusKm).GreaterThan(0).LessThanOrEqualTo(MaxRadiusKm);
        RuleFor(query => query.Category)
            .Must(value => PlaceCategories.Parse(value).All(PlaceCategories.All.Contains))
            .WithMessage($"Category must be a comma-separated list of: {string.Join(", ", PlaceCategories.All)}.");
    }
}
