using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Catalog.Map;
using Voyara.Application.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Places.Queries.GetNearbyPlaces;

/// <summary>Combines published destinations (as landmarks) with live map data, nearest first.</summary>
public sealed class GetNearbyPlacesQueryHandler
    : IRequestHandler<GetNearbyPlacesQuery, Result<NearbyPlacesResponse>>
{
    private const int MaxPerCategory = 30;
    private const int MaxDestinations = 500;

    private readonly IPlacesProvider _provider;
    private readonly IDestinationMapReader _destinations;

    public GetNearbyPlacesQueryHandler(IPlacesProvider provider, IDestinationMapReader destinations)
    {
        _provider = provider;
        _destinations = destinations;
    }

    public async Task<Result<NearbyPlacesResponse>> Handle(GetNearbyPlacesQuery request, CancellationToken cancellationToken)
    {
        var categories = PlaceCategories.Parse(request.Category);
        var places = new List<NearbyPlaceDto>();

        if (categories.Contains(PlaceCategories.Landmark))
            places.AddRange(await PublishedDestinationsAsync(request, cancellationToken));

        var published = places.ToArray();
        var external = await _provider.FindAsync(
            request.Latitude, request.Longitude, request.RadiusKm, categories, cancellationToken);

        foreach (var place in external ?? [])
        {
            var distance = GeoMath.DistanceKm(request.Latitude, request.Longitude, place.Latitude, place.Longitude);
            if (distance > request.RadiusKm || published.Any(destination => IsSamePlace(destination, place)))
                continue;

            places.Add(new NearbyPlaceDto(
                place.Id, place.Category, place.Name, place.NameEn, place.NameAr,
                place.Latitude, place.Longitude, Math.Round(distance, 3),
                place.Address, place.Phone, place.OpeningHours, DestinationId: null));
        }

        var truncated = new List<string>();
        var items = new List<NearbyPlaceDto>();
        foreach (var group in places.GroupBy(place => place.Category))
        {
            var ordered = group.OrderBy(place => place.DistanceKm).ToList();
            if (ordered.Count > MaxPerCategory)
                truncated.Add(group.Key);
            items.AddRange(ordered.Take(MaxPerCategory));
        }

        return Result.Success(new NearbyPlacesResponse(
            items.OrderBy(place => place.DistanceKm).ToList(),
            truncated,
            LiveDataAvailable: external is not null));
    }

    private async Task<IEnumerable<NearbyPlaceDto>> PublishedDestinationsAsync(
        GetNearbyPlacesQuery request,
        CancellationToken cancellationToken)
    {
        var destinations = await _destinations.GetInBoundsAsync(
            GeoMath.BoundsAround(request.Latitude, request.Longitude, request.RadiusKm),
            new MapDestinationFilter(null, null, null),
            MaxDestinations,
            cancellationToken);

        return destinations
            .Select(destination => (
                destination,
                distance: GeoMath.DistanceKm(request.Latitude, request.Longitude, destination.Latitude, destination.Longitude)))
            .Where(entry => entry.distance <= request.RadiusKm)
            .Select(entry =>
            {
                var english = MapNames.Resolve(entry.destination.Names, "en");
                return new NearbyPlaceDto(
                    $"destination/{entry.destination.Id}", PlaceCategories.Landmark,
                    english, english, MapNames.Resolve(entry.destination.Names, "ar"),
                    entry.destination.Latitude, entry.destination.Longitude, Math.Round(entry.distance, 3),
                    Address: null, Phone: null, OpeningHours: null, DestinationId: entry.destination.Id);
            });
    }

    // A published destination also exists in the map data, so it is listed only once.
    private static bool IsSamePlace(NearbyPlaceDto destination, ExternalPlace place)
        => place.Category == PlaceCategories.Landmark
           && new[] { place.Name, place.NameEn, place.NameAr }.Any(name =>
               name is not null
               && (string.Equals(name, destination.NameEn, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(name, destination.NameAr, StringComparison.OrdinalIgnoreCase)));
}
