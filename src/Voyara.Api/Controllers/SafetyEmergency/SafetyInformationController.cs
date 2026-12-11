using Microsoft.AspNetCore.Mvc;
using Voyara.Application.SafetyEmergency.Queries;

namespace Voyara.Api.Controllers.SafetyEmergency;

/// <summary>Public retrieval of safety information (F23-04).</summary>
[Route("api/v1")]
public sealed class SafetyInformationController : BaseApiController
{
    /// <summary>
    /// Gets the safety information of a published destination: emergency numbers of the destination, its city and its
    /// country (destination first), the embassies in its country (optionally only <paramref name="nationality"/>, an ISO
    /// 3166-1 alpha-2 code), and the safety guides.
    /// </summary>
/// <remarks>HTTP GET /api/v1/destinations/{destinationId:guid}/safety. No controller or action authorization attribute is applied.</remarks>
/// <param name="destinationId">Identifier of the destination addressed by the request.</param>
/// <param name="nationality">Nationality code used to select localized or country-specific information.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the destination safety representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the destination safety representation.</response>/// <response code="200">The request succeeded and returned the destination safety data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("destinations/{destinationId:guid}/safety")]
    [ProducesResponseType(typeof(global::Voyara.Application.SafetyEmergency.DestinationSafetyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetDestinationSafety(
        Guid destinationId, [FromQuery] string? nationality, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetDestinationSafetyQuery(destinationId, nationality), cancellationToken));

    /// <summary>Lists safety guides ordered by title. Pages start at 1.</summary>
/// <remarks>HTTP GET /api/v1/safety-guides. No controller or action authorization attribute is applied.</remarks>
/// <param name="search">Optional text used to filter matching records.</param>
/// <param name="page">One-based page number to return.</param>
/// <param name="pageSize">Maximum number of items to include in a page.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
///     /// <returns>The operation returns <c>200 OK</c> with a collection of safety guide records on success.</returns><returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned a collection of safety guide records.</response><response code="200">The request succeeded and returned the paged result&lt;safety guide response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("safety-guides")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.SafetyEmergency.SafetyGuideResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ListGuides(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(new ListSafetyGuidesQuery(search, page, pageSize), cancellationToken));

    /// <summary>Gets one safety guide with its steps.</summary>
/// <remarks>HTTP GET /api/v1/safety-guides/{id:guid}. No controller or action authorization attribute is applied.</remarks>
/// <param name="id">Identifier of the safety-guide addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with the safety guide representation on success.</returns>urns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned the safety guide representation.</response>ponse code="200">The request succeeded and returned the safety guide data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("safety-guides/{id:guid}")]
    [ProducesResponseType(typeof(global::Voyara.Application.SafetyEmergency.SafetyGuideResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetGuide(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetSafetyGuideByIdQuery(id), cancellationToken));
}
