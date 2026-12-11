using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Application.Community.Queries.GetDestinationReviews;

namespace Voyara.Api.Controllers.Community;

/// <summary>
/// Public endpoints for destination reviews.
/// </summary>
[Route("api/v1/destinations/{destinationId:guid}/reviews")]
public sealed class DestinationReviewsController : BaseApiController
{
    /// <summary>
    /// Retrieves a paginated list of approved reviews for a destination.
    /// </summary>
    /// <param name="destinationId">The destination identifier.</param>
    /// <param name="page">The one-based page number.</param>
    /// <param name="pageSize">The number of reviews per page.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP GET . No authentication is required.</remarks>
    /// <returns>The operation returns <c>200 OK</c> with a collection of public review records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of public review records.</response>/// <response code="200">The request succeeded and returned the paged result&lt;public review response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.Community.DTOs.PublicReviewResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetDestinationReviews(
        [FromRoute] Guid destinationId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var query = new GetDestinationReviewsQuery(
            destinationId,
            page,
            pageSize);

        return HandleResult(await Sender.Send(query, cancellationToken));
    }
}