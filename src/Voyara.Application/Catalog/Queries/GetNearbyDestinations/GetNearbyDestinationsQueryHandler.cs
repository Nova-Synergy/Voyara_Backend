using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Catalog.Map;
using Voyara.Application.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Catalog.Queries.GetNearbyDestinations;

/// <summary>Handles nearby queries: a bounding-box prefilter in the database, then exact distance in memory.</summary>
public sealed class GetNearbyDestinationsQueryHandler
    : IRequestHandler<GetNearbyDestinationsQuery, Result<MapDestinationsResponse>>
{
    /// <summary>Most candidates read from the database before the exact radius check.</summary>
    internal const int MaxCandidates = 2000;

    private readonly IDestinationMapReader _reader;

    /// <summary>Creates the handler.</summary>
    public GetNearbyDestinationsQueryHandler(IDestinationMapReader reader) => _reader = reader;

    /// <inheritdoc />
    public async Task<Result<MapDestinationsResponse>> Handle(
        GetNearbyDestinationsQuery request,
        CancellationToken cancellationToken)
    {
        var bounds = GeoMath.BoundsAround(request.Latitude, request.Longitude, request.RadiusKm);
        var filter = new MapDestinationFilter(request.CategoryId, request.CityId, request.MinRating);

        var candidates = await _reader.GetInBoundsAsync(bounds, filter, MaxCandidates, cancellationToken);

        var within = candidates
            .Select(d => (Destination: d, Distance: GeoMath.DistanceKm(request.Latitude, request.Longitude, d.Latitude, d.Longitude)))
            .Where(x => x.Distance <= request.RadiusKm)
            .OrderBy(x => x.Distance)
            .ThenByDescending(x => x.Destination.PopularityScore)
            .ToList();

        var truncated = within.Count > request.Limit || candidates.Count >= MaxCandidates;

        var items = within
            .Take(request.Limit)
            .Select(x => new MapDestinationResponse(
                x.Destination.Id, MapNames.Resolve(x.Destination.Names, request.Language),
                x.Destination.Latitude, x.Destination.Longitude, x.Destination.CityId, x.Destination.CategoryId,
                x.Destination.AverageRating, x.Destination.ReviewCount, x.Destination.PopularityScore,
                x.Destination.CoverImageUrl, Math.Round(x.Distance, 3)))
            .ToList();

        return new MapDestinationsResponse(items, items.Count, truncated);
    }
}
