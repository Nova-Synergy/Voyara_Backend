using Microsoft.AspNetCore.Mvc;
using Voyara.Application.Catalog.Queries.GetMapDestinations;
using Voyara.Application.Catalog.Queries.GetNearbyDestinations;

namespace Voyara.Api.Controllers.Catalog;

/// <summary>Public interactive-map endpoints over published destinations.</summary>
[Route("api/v1/map")]
public sealed class MapController : BaseApiController
{
    /// <summary>
    /// Gets the destination markers inside a viewport. When minLongitude is greater than maxLongitude the
    /// viewport crosses the antimeridian. Optional filters: category, city, minimum rating.
    /// </summary>
    [HttpGet("destinations")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetDestinations(
        [FromQuery] double minLatitude,
        [FromQuery] double minLongitude,
        [FromQuery] double maxLatitude,
        [FromQuery] double maxLongitude,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? cityId,
        [FromQuery] double? minRating,
        [FromQuery] string? language,
        [FromQuery] int limit = GetMapDestinationsQuery.DefaultLimit,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetMapDestinationsQuery(
                minLatitude, minLongitude, maxLatitude, maxLongitude,
                categoryId, cityId, minRating, language, limit),
            cancellationToken));

    /// <summary>Gets the destinations within a radius (km) of a point, nearest first, with their distance.</summary>
    [HttpGet("destinations/nearby")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetNearby(
        [FromQuery] double latitude,
        [FromQuery] double longitude,
        [FromQuery] double radiusKm,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? cityId,
        [FromQuery] double? minRating,
        [FromQuery] string? language,
        [FromQuery] int limit = GetMapDestinationsQuery.DefaultLimit,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetNearbyDestinationsQuery(latitude, longitude, radiusKm, categoryId, cityId, minRating, language, limit),
            cancellationToken));
}
