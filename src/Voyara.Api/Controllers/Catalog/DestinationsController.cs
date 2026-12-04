using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.Catalog;
using Voyara.Api.Localization;
using Voyara.Application.Catalog.Commands.CreateDestination;
using Voyara.Application.Catalog.Queries.GetDestinationById;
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
    [HttpGet]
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
    [HttpGet("{id:guid}")]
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

    /// <summary>Gets category, geography, opening hours, exceptions and ticket prices for a destination.</summary>
    [HttpGet("{id:guid}/related-information")]
    [AllowAnonymous]
    public async Task<IActionResult> GetRelatedInformation(
        Guid id,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new GetDestinationRelatedInformationQuery(id),
            cancellationToken));

    /// <summary>Gets the ordered image gallery of a destination.</summary>
    [HttpGet("{id:guid}/images")]
    [AllowAnonymous]
    public async Task<IActionResult> GetImages(
        Guid id,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new GetDestinationImagesQuery(id),
            cancellationToken));

    /// <summary>Gets approved, paginated reviews for a destination.</summary>
    [HttpGet("{id:guid}/reviews")]
    [AllowAnonymous]
    public async Task<IActionResult> GetReviews(
        Guid id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetDestinationReviewsQuery(id, page, pageSize),
            cancellationToken));

    /// <summary>Creates a new destination in Draft status.</summary>
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateDestinationRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new CreateDestinationCommand(
                request.Name,
                request.Description,
                request.Latitude,
                request.Longitude,
                request.CityId,
                request.CategoryId,
                request.EstimatedVisitMinutes),
            cancellationToken));
}
