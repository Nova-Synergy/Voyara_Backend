using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.Community;
using Voyara.Application.Community.Commands.CreateReview;
using Voyara.Application.Community.Commands.DeleteReview;
using Voyara.Application.Community.Commands.UpdateReview;

namespace Voyara.Api.Controllers.Community;

/// <summary>
/// Endpoints for managing reviews submitted by the current tourist.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.TouristOnly)]
[Route("api/v1/reviews")]
public sealed class ReviewsController : BaseApiController
{
    /// <summary>
    /// Creates a review for a destination.
    /// </summary>
    /// <param name="request">The request payload containing the destination ID, rating, review text, and visit date.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    /// A <see cref="StatusCodes.Status201Created"/> response containing the created review identifier on success;
    /// otherwise, a mapped error response.
    /// </returns>
    [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        [FromBody] CreateReviewRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new CreateReviewCommand(
                request.DestinationId,
                request.Rating,
                request.Text,
                request.VisitDate),
            cancellationToken);

        return result.IsSuccess
            ? StatusCode(
                StatusCodes.Status201Created,
                new { id = result.Value })
            : HandleResult(result);
    }

    /// <summary>
    /// Updates a review owned by the current tourist.
    /// </summary>
    /// <param name="id">The unique identifier of the review to update.</param>
    /// <param name="request">The request payload containing the updated rating, review text, and visit date.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The action result mapped from the <see cref="UpdateReviewCommand"/> outcome.</returns>
    [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateReviewRequest request,
        CancellationToken cancellationToken)
        => HandleResult(
            await Sender.Send(
                new UpdateReviewCommand(
                    id,
                    request.Rating,
                    request.Text,
                    request.VisitDate),
                cancellationToken));

    /// <summary>
    /// Deletes a review owned by the current tourist.
    /// </summary>
    /// <param name="id">The unique identifier of the review to delete.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The action result mapped from the <see cref="DeleteReviewCommand"/> outcome.</returns>
    [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
        => HandleResult(
            await Sender.Send(
                new DeleteReviewCommand(id),
                cancellationToken));
}