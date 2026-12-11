using Microsoft.AspNetCore.Mvc;
using Voyara.Application.DTOs;
using Voyara.Application.Recommendations.Commands.SubmitRecommendationFeedback;
using Voyara.Application.Recommendations.Queries.GetActivityRecommendations;
using Voyara.Application.Recommendations.Queries.GetDestinationRecommendations;
using Voyara.Application.Recommendations.Queries.GetJourneyRecommendations;

namespace Voyara.Api.Controllers.Planning;

/// <summary>
/// AI and popularity-based recommendation endpoints.
/// </summary>
[Route("api/v1/[controller]")]
public sealed class RecommendationsController : BaseApiController
{
    /// <summary>
    /// Retrieves personalized or trending destination recommendations.
    /// </summary>
    /// <param name="limit">Maximum recommendations to return (defaults to 5).</param>
    /// <param name="cityId">Optional city filter.</param>
    /// <param name="categoryId">Optional category filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP GET /api/v1/Recommendations/destinations. No controller or action authorization attribute is applied.</remarks>
    /// <returns>The operation returns <c>200 OK</c> with a collection of destination recommendation records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of destination recommendation records.</response>/// <response code="200">The request succeeded and returned the i read only list&lt;destination recommendation response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("destinations")]
    [ProducesResponseType(typeof(IReadOnlyList<global::Voyara.Application.DTOs.DestinationRecommendationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetDestinationRecommendations(
        [FromQuery] int limit = 5,
        [FromQuery] Guid? cityId = null,
        [FromQuery] Guid? categoryId = null,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetDestinationRecommendationsQuery(limit, cityId, categoryId),
            cancellationToken));

    /// <summary>
    /// Retrieves personalized or trending journey recommendations.
    /// </summary>
    /// <param name="limit">Maximum recommendations to return (defaults to 5).</param>
    /// <param name="totalDays">Optional duration filter in days.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP GET /api/v1/Recommendations/journeys. No controller or action authorization attribute is applied.</remarks>
///     /// <returns>The operation returns <c>200 OK</c> with a collection of journey recommendation records on success.</returns><returns>The response is <c>200 OK</c> and contains a collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned a collection of journey recommendation records.</response><response code="200">The request succeeded and returned the i read only list&lt;journey recommendation response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("journeys")]
    [ProducesResponseType(typeof(IReadOnlyList<global::Voyara.Application.DTOs.JourneyRecommendationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetJourneyRecommendations(
        [FromQuery] int limit = 5,
        [FromQuery] int? totalDays = null,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetJourneyRecommendationsQuery(limit, totalDays),
            cancellationToken));

    /// <summary>
    /// Retrieves personalized or trending activity recommendations.
    /// </summary>
    /// <param name="limit">Maximum recommendations to return (defaults to 5).</param>
    /// <param name="cityId">Optional city filter.</param>
    /// <param name="categoryId">Optional category filter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP GET /api/v1/Recommendations/activities. No controller or action authorization attribute is applied.</remarks>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with a collection of activity recommendation records on success.</returns>urns>The response is <c>200 OK</c> and contains a collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned a collection of activity recommendation records.</response>ponse code="200">The request succeeded and returned the i read only list&lt;activity recommendation response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("activities")]
    [ProducesResponseType(typeof(IReadOnlyList<global::Voyara.Application.DTOs.ActivityRecommendationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetActivityRecommendations(
        [FromQuery] int limit = 5,
        [FromQuery] Guid? cityId = null,
        [FromQuery] Guid? categoryId = null,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetActivityRecommendationsQuery(limit, cityId, categoryId),
            cancellationToken));

    /// <summary>
    /// Submits tourist feedback or ratings for a recommended destination.
    /// </summary>
    /// <param name="request">Feedback payload containing destination, score, and optional reason.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP POST /api/v1/Recommendations/feedback. No controller or action authorization attribute is applied.</remarks>
/// <returns    /// <returns>The operation returns <c>200 OK</c> with the recommendation feedback representation on success.</returns>>The response is <c>200 OK</c> and contains a collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <respons    /// <response code="200">The request succeeded and returned the recommendation feedback representation.</response>e code="200">The request succeeded and returned the recommendation feedback data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("feedback")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.RecommendationFeedbackResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> SubmitRecommendationFeedback(
        [FromBody] SubmitRecommendationFeedbackRequest request,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new SubmitRecommendationFeedbackCommand(request.DestinationId, request.Score, request.FeedbackReason),
            cancellationToken));
}
