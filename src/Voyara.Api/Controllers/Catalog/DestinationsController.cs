using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Contracts.Catalog;
using Voyara.Api.Localization;
using Voyara.Application.Catalog.Commands.CreateDestination;
using Voyara.Application.Catalog.Queries.GetDestinationById;
using Voyara.Application.Catalog.Queries.SearchDestinations;

namespace Voyara.Api.Controllers.Catalog;

/// <summary>Public destination endpoints (Catalog reference slice).</summary>
[Route("api/v1/[controller]")]
public sealed class DestinationsController : BaseApiController
{
    /// <summary>Searches destinations with paging, localized for the caller.</summary>
    /// <param name="searchTerm">Text to look for in the translations.</param>
    /// <param name="page">Page number, starting at 1.</param>
    /// <param name="pageSize">Number of items per page.</param>
    /// <param name="lang">Preferred language; takes priority over the Accept-Language header.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] string? searchTerm,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        Response.Headers.Append("Vary", "Accept-Language");

        var query = new SearchDestinationsQuery(searchTerm, page, pageSize, Request.GetPreferredLanguages(lang));
        return HandleResult(await Sender.Send(query, cancellationToken));
    }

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

    /// <summary>Creates a new destination in Draft status.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(CreateDestinationRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new CreateDestinationCommand(
                request.Name,
                request.Description,
                request.Latitude,
                request.Longitude,
                request.CityId,
                request.CategoryId),
            cancellationToken));
}
