using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Contracts.Guides;
using Voyara.Application.Guides.Commands.CreateGuideReview;
using Voyara.Application.Guides.Queries.GetGuideReviewById;

namespace Voyara.Api.Controllers.Guides
{

    /// <summary>Reviews written by tourists for completed sessions. The list per guide is <c>GET api/v1/guides/{id}/reviews</c>.</summary>
    [ApiController]
    [Route("api/v1/guide-reviews")]
    public sealed class GuideReviewsController : BaseApiController
    {
        /// <summary>Creates a review for a completed request owned by the current tourist.</summary>
/// <remarks>HTTP POST /api/v1/guide-reviews. Requires authentication.</remarks>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>201 Created</c> with the new resource identifier on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="201">The resource was created and the new resource identifier is returned.</response>/// <response code="201">The resource was created and its identifier is returned.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpPost]
        [Authorize]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> Create([FromBody] CreateGuideReviewRequest request, CancellationToken cancellationToken)
        {
            var result = await Sender.Send(
                new CreateGuideReviewCommand(request.GuideRequestId, request.Rating, request.Text), cancellationToken);

            return result.IsSuccess
                ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
                : HandleResult(result);
        }

        /// <summary>Gets one review.</summary>
/// <remarks>HTTP GET /api/v1/guide-reviews/{id:guid}. No authentication is required.</remarks>
/// <param name="id">Identifier of the guide-review addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the guide review representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the guide review representation.</response>/// <response code="200">The request succeeded and returned the guide review data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("{id:guid}")]
        [AllowAnonymous]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Guides.GuideReviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetGuideReviewByIdQuery(id), cancellationToken));
    }

}
