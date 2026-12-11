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
/// <remarks>HTTP GET /api/v1/map/destinations. No controller or action authorization attribute is applied.</remarks>
/// <param name="minLatitude">Optional min latitude value used to filter or select the requested data.</param>
/// <param name="minLongitude">Optional min longitude value used to filter or select the requested data.</param>
/// <param name="maxLatitude">Optional max latitude value used to filter or select the requested data.</param>
/// <param name="maxLongitude">Optional max longitude value used to filter or select the requested data.</param>
/// <param name="categoryId">Identifier of the category used to filter or associate the record.</param>
/// <param name="cityId">Identifier of the city used to filter or associate the record.</param>
/// <param name="minRating">Optional min rating value used to filter or select the requested data.</param>
/// <param name="language">Language code used to select localized content.</param>
/// <param name="limit">Optional limit value used to filter or select the requested data.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the map destinations representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the map destinations representation.</response>/// <response code="200">The request succeeded and returned the map destinations data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("destinations")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.MapDestinationsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP GET /api/v1/map/destinations/nearby. No controller or action authorization attribute is applied.</remarks>
/// <param name="latitude">Optional latitude value used to filter or select the requested data.</param>
/// <param name="longitude">Optional longitude value used to filter or select the requested data.</param>
/// <param name="radiusKm">Optional radius km value used to filter or select the requested data.</param>
/// <param name="categoryId">Identifier of the category used to filter or associate the record.</param>
/// <param name="cityId">Identifier of the city used to filter or associate the record.</param>
/// <param name="minRating">Optional min rating value used to filter or select the requested data.</param>
/// <param name="language">Language code used to select localized content.</param>
/// <param name="limit">Optional limit value used to filter or select the requested data.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
///     /// <returns>The operation returns <c>200 OK</c> with the map destinations representation on success.</returns><returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the map destinations representation.</response><response code="200">The request succeeded and returned the map destinations data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("destinations/nearby")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.MapDestinationsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
