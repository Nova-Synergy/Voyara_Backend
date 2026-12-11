using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.Catalog.Map;
using Voyara.Application.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Catalog.Queries.GetMapDestinations;

/// <summary>Handles map viewport queries.</summary>
public sealed class GetMapDestinationsQueryHandler
    : IRequestHandler<GetMapDestinationsQuery, Result<MapDestinationsResponse>>
{
    private readonly IDestinationMapReader _reader;

    /// <summary>Creates the handler.</summary>
    public GetMapDestinationsQueryHandler(IDestinationMapReader reader) => _reader = reader;

    /// <inheritdoc />
    public async Task<Result<MapDestinationsResponse>> Handle(
        GetMapDestinationsQuery request,
        CancellationToken cancellationToken)
    {
        var limit = Math.Clamp(request.Limit, 1, GetMapDestinationsQuery.MaxLimit);
        var bounds = new MapBounds(request.MinLatitude, request.MinLongitude, request.MaxLatitude, request.MaxLongitude);
        var filter = new MapDestinationFilter(request.CategoryId, request.CityId, request.MinRating);

        // Ask for one extra row to know whether the result was cut off.
        var rows = await _reader.GetInBoundsAsync(bounds, filter, limit + 1, cancellationToken);
        var truncated = rows.Count > limit;

        var items = rows
            .Take(limit)
            .Select(d => new MapDestinationResponse(
                d.Id, MapNames.Resolve(d.Names, request.Language), d.Latitude, d.Longitude, d.CityId, d.CategoryId,
                d.AverageRating, d.ReviewCount, d.PopularityScore, d.CoverImageUrl, null))
            .ToList();

        return new MapDestinationsResponse(items, items.Count, truncated);
    }
}
