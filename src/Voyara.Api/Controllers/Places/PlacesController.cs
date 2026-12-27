using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Voyara.Api.RateLimiting;
using Voyara.Application.DTOs;
using Voyara.Application.Places.Queries.GetNearbyPlaces;

namespace Voyara.Api.Controllers.Places;

/// <summary>Public search for places around a position.</summary>
[Route("api/v1/places")]
public sealed class PlacesController : BaseApiController
{
    /// <summary>
    /// Gets services, dining, landmarks and transport around a point, nearest first. Data comes from
    /// published destinations and OpenStreetMap.
    /// </summary>
    /// <param name="latitude">Latitude of the point, -90 to 90.</param>
    /// <param name="longitude">Longitude of the point, -180 to 180.</param>
    /// <param name="radiusKm">Search radius in kilometres, up to 10.</param>
    /// <param name="category">Comma-separated categories; all of them when empty.</param>
    /// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <response code="200">The places near the point.</response>
    /// <response code="400">A query value is missing or invalid.</response>
    /// <response code="429">Too many requests.</response>
    [HttpGet("nearby")]
    [DistributedRateLimit("places-nearby", 60, 60)]
    [ProducesResponseType(typeof(NearbyPlacesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetNearby(
        [FromQuery(Name = "lat"), BindRequired] double latitude,
        [FromQuery(Name = "lng"), BindRequired] double longitude,
        [FromQuery(Name = "radius")] double radiusKm = 2,
        [FromQuery] string? category = null,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetNearbyPlacesQuery(latitude, longitude, radiusKm, category),
            cancellationToken));
}
