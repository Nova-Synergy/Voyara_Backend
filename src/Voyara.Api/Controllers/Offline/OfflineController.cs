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
/// <remarks>HTTP GET /api/v1/offline/information. No authentication is required.</remarks>
    /// <returns>The operation returns <c>200 OK</c> with the offline information representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the offline information representation.</response>/// <response code="200">The request succeeded and returned the offline information data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("information")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.OfflineInformationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetInformation(
        [FromQuery] OfflineFilterRequest filter,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetOfflineInformationQuery(filter.ToFilter()), cancellationToken));

    /// <summary>Gets everything needed to use one published destination without a connection.</summary>
    /// <param name="id">The destination identifier.</param>
    /// <param name="filter">What to keep; also carries the preferred language.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
/// <remarks>HTTP GET /api/v1/offline/destinations/{id:guid}. No authentication is required.</remarks>
///     /// <returns>The operation returns <c>200 OK</c> with the destination offline data representation on success.</returns><returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the destination offline data representation.</response><response code="200">The request succeeded and returned the destination offline data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("destinations/{id:guid}")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.DestinationOfflineDataResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP GET /api/v1/offline/package. No authentication is required.</remarks>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with the offline package representation on success.</returns>urns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned the offline package representation.</response>ponse code="200">The request succeeded and returned the offline package data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("package")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.OfflinePackageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
