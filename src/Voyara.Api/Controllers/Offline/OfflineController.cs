using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Contracts.Offline;
using Voyara.Api.Localization;
using Voyara.Application.OfflineInformation.Queries.GenerateOfflinePackage;
using Voyara.Application.OfflineInformation.Queries.GetDestinationOfflineData;
using Voyara.Application.OfflineInformation.Queries.GetOfflineInformation;

namespace Voyara.Api.Controllers.Offline;

/// <summary>Offline travel information: general information, destination data and packages.</summary>
[AllowAnonymous]
[Route("api/v1/offline")]
public sealed class OfflineController : BaseApiController
{
    /// <summary>
    /// Gets general offline information: safety guides, embassy contacts and awareness articles.
    /// </summary>
    /// <param name="filter">What to keep.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    [HttpGet("information")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetInformation(
        [FromQuery] OfflineFilterRequest filter,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetOfflineInformationQuery(filter.ToFilter()), cancellationToken));

    /// <summary>Gets everything needed to use one published destination without a connection.</summary>
    /// <param name="id">The destination identifier.</param>
    /// <param name="filter">What to keep; also carries the preferred language.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    [HttpGet("destinations/{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetDestination(
        Guid id,
        [FromQuery] OfflineFilterRequest filter,
        CancellationToken cancellationToken)
    {
        Response.Headers.Append("Vary", "Accept-Language");

        var query = new GetDestinationOfflineDataQuery(
            id, Request.GetPreferredLanguages(filter.Lang), filter.ToFilter());
        var result = await Sender.Send(query, cancellationToken);

        if (result.IsSuccess)
            Response.Headers.ContentLanguage = result.Value.LanguageCode;

        return HandleResult(result);
    }

    /// <summary>
    /// Generates an offline travel package for up to 50 published destinations. Pass the identifiers as
    /// repeated <c>destinationIds</c> query values.
    /// </summary>
    /// <param name="destinationIds">The destinations to include.</param>
    /// <param name="filter">What to keep; also carries the preferred language.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    [HttpGet("package")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPackage(
        [FromQuery] Guid[] destinationIds,
        [FromQuery] OfflineFilterRequest filter,
        CancellationToken cancellationToken)
    {
        Response.Headers.Append("Vary", "Accept-Language");

        var query = new GenerateOfflinePackageQuery(
            destinationIds, Request.GetPreferredLanguages(filter.Lang), filter.ToFilter());
        return HandleResult(await Sender.Send(query, cancellationToken));
    }
}
