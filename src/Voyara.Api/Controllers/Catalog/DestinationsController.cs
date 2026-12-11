using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.Catalog;
using Voyara.Api.Localization;
using Voyara.Application.Catalog.Commands.CreateDestination;
using Voyara.Application.Catalog.Queries.GetDestinationById;
using Voyara.Application.Catalog.Queries.GetDestinationCoordinates;
using Voyara.Application.Catalog.Queries.SearchDestinations;
using Voyara.Application.Catalog.Queries.GetDestinationImages;
using Voyara.Application.Catalog.Queries.GetDestinationRelatedInformation;
using Voyara.Application.Community.Queries.GetDestinationReviews;

namespace Voyara.Api.Controllers.Catalog;

/// <summary>Public destination endpoints (Catalog reference slice).</summary>
[Route("api/v1/[controller]")]
public sealed class DestinationsController : BaseApiController
{
    /// <summary>Searches published destinations by text, location, category, rating and price, with sorting and paging.</summary>
    /// <param name="request">Search parameters taken from the query string.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP GET /api/v1/Destinations. No controller or action authorization attribute is applied.</remarks>
    /// <returns>The operation returns <c>200 OK</c> with a collection of destination summary records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of destination summary records.</response>/// <response code="200">The request succeeded and returned the paged result&lt;destination summary response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.DTOs.DestinationSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Search(
        [FromQuery] SearchDestinationsRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new SearchDestinationsQuery(
                request.SearchTerm,
                request.Lang,
                request.CountryId,
                request.CityId,
                request.CategoryId,
                request.MinRating,
                request.MaxPrice,
                request.Currency,
                request.SortBy,
                request.SortDirection,
                request.Page,
                request.PageSize),
            cancellationToken));

    /// <summary>Gets a single destination by identifier, localized for the caller.</summary>
    /// <param name="id">Identifier of the destination.</param>
    /// <param name="lang">Preferred language; takes priority over the Accept-Language header.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
/// <remarks>HTTP GET /api/v1/Destinations/{id:guid}. No controller or action authorization attribute is applied.</remarks>
///     /// <returns>The operation returns <c>200 OK</c> with the destination representation on success.</returns><returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the destination representation.</response><response code="200">The request succeeded and returned the destination data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.DestinationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(
        Guid id,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Response.Headers.Append("Vary", "Accept-Language");

        var query = new GetDestinationByIdQuery(id, Request.GetPreferredLanguages(lang));
        var result = await Sender.Send(query, cancellationToken);

        if (result.IsSuccess && result.Value.LanguageCode is { } languageCode)
            Response.Headers.ContentLanguage = languageCode;

        return HandleResult(result);
    }

    /// <summary>Gets the map coordinates of a published destination.</summary>
/// <remarks>HTTP GET /api/v1/Destinations/{id:guid}/coordinates. No controller or action authorization attribute is applied.</remarks>
/// <param name="id">Identifier of the coordinate addressed by this operation.</param>
/// <param name="language">Language code used to select localized content.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with the destination coordinates representation on success.</returns>urns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned the destination coordinates representation.</response>ponse code="200">The request succeeded and returned the destination coordinates data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:guid}/coordinates")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.DestinationCoordinatesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetCoordinates(
        Guid id,
        [FromQuery] string? language,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetDestinationCoordinatesQuery(id, language), cancellationToken));

    /// <summary>Creates a new destination in Draft status.</summary>
/// <remarks>HTTP POST /api/v1/Destinations. Requires authentication and administrator authorization.</remarks>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns    /// <returns>The operation returns <c>200 OK</c> with the resource identifier on success.</returns>>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <respons    /// <response code="200">The request succeeded and returned the resource identifier.</response>e code="200">The request succeeded and returned the guid data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(CreateDestinationRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new CreateDestinationCommand(
                request.CityId,
                request.CategoryId,
                request.EstimatedVisitMinutes,
                request.LanguageCode,
                request.Name,
                request.Description,
                request.CultureNotes,
                request.Latitude,
                request.Longitude),
            cancellationToken));
}
