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
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [AllowAnonymous]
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