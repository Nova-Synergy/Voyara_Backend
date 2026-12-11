using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.RateLimiting;
using Voyara.Application.AiAssistant.Commands.ArchiveConversation;
using Voyara.Application.AiAssistant.Commands.CreateConversation;
using Voyara.Application.AiAssistant.Commands.RequestTravelRecommendations;
using Voyara.Application.AiAssistant.Commands.SendMessage;
using Voyara.Application.AiAssistant.Commands.UpdateRequirements;
using Voyara.Application.AiAssistant.Queries.GetConversationById;
using Voyara.Application.AiAssistant.Queries.GetConversationContext;
using Voyara.Application.AiAssistant.Queries.GetMyConversations;
using Voyara.Application.DTOs;

namespace Voyara.Api.Controllers.AiAssistant;

/// <summary>
/// AI Travel Assistant conversation management and chat endpoints powered by local Ollama LLM.
/// </summary>
[Authorize]
[DistributedRateLimit("ai", permitLimit: 10, windowSeconds: 60, partitionByUser: true)]
[Route("api/v1/[controller]")]
public sealed class AssistantController : BaseApiController
{
    /// <summary>
    /// Starts a new conversational planning session with the AI assistant.
    /// </summary>
    /// <param name="request">Optional language preference payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP POST /api/v1/Assistant/conversations. Requires authentication.</remarks>
    /// <returns>The operation returns <c>200 OK</c> with the conversation detail representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the conversation detail representation.</response>/// <response code="200">The request succeeded and returned the conversation detail data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="429">The request quota for this client has been exceeded.</response>
/// <response code="503">The shared rate-limit service is temporarily unavailable.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("conversations")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.ConversationDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateConversation(
        [FromBody] CreateConversationRequest? request,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new CreateConversationCommand(request?.Language ?? "en"),
            cancellationToken));

    /// <summary>
    /// Retrieves AI planning conversations for the authenticated tourist with paging.
    /// </summary>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">Number of conversations per page.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP GET /api/v1/Assistant/conversations. Requires authentication.</remarks>
///     /// <returns>The operation returns <c>200 OK</c> with a collection of conversation summary records on success.</returns><returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned a collection of conversation summary records.</response><response code="200">The request succeeded and returned the paged result&lt;conversation summary response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="429">The request quota for this client has been exceeded.</response>
/// <response code="503">The shared rate-limit service is temporarily unavailable.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("conversations")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.DTOs.ConversationSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMyConversations(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetMyConversationsQuery(page, pageSize),
            cancellationToken));

    /// <summary>
    /// Retrieves a specific conversation session and its complete message history.
    /// </summary>
    /// <param name="id">The conversation identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP GET /api/v1/Assistant/conversations/{id:guid}. Requires authentication.</remarks>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with the conversation detail representation on success.</returns>urns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned the conversation detail representation.</response>ponse code="200">The request succeeded and returned the conversation detail data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="429">The request quota for this client has been exceeded.</response>
/// <response code="503">The shared rate-limit service is temporarily unavailable.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("conversations/{id:guid}")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.ConversationDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetConversationById(
        Guid id,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetConversationByIdQuery(id),
            cancellationToken));

    /// <summary>
    /// Retrieves the assembled AI planning context and matching catalog destinations for a conversation.
    /// </summary>
    /// <param name="id">The conversation identifier.</param>
    /// <param name="searchHint">Optional keyword to filter catalog destinations.</param>
    /// <param name="maxDestinations">Maximum number of catalog destinations to include (default: 5).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP GET /api/v1/Assistant/conversations/{id:guid}/context. Requires authentication.</remarks>
/// <returns    /// <returns>The operation returns <c>200 OK</c> with the ai conversation context representation on success.</returns>>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <respons    /// <response code="200">The request succeeded and returned the ai conversation context representation.</response>e code="200">The request succeeded and returned the ai conversation context data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="429">The request quota for this client has been exceeded.</response>
/// <response code="503">The shared rate-limit service is temporarily unavailable.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("conversations/{id:guid}/context")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.AiConversationContextDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetConversationContext(
        Guid id,
        [FromQuery] string? searchHint = null,
        [FromQuery] int maxDestinations = 5,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetConversationContextQuery(id, searchHint, maxDestinations),
            cancellationToken));

    /// <summary>
    /// Sends a prompt/message to the AI assistant within an active session and receives the LLM completion.
    /// </summary>
    /// <param name="id">The conversation identifier.</param>
    /// <param name="request">The message content payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP POST /api/v1/Assistant/conversations/{id:guid}/messages. Requires authentication.</remarks>
/// <returns>The    /// <returns>The operation returns <c>200 OK</c> with the message representation on success.</returns> response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response co    /// <response code="200">The request succeeded and returned the message representation.</response>de="200">The request succeeded and returned the message data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="429">The request quota for this client has been exceeded.</response>
/// <response code="503">The shared rate-limit service is temporarily unavailable.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("conversations/{id:guid}/messages")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> SendMessage(
        Guid id,
        [FromBody] SendMessageRequest request,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new SendMessageToAssistantCommand(id, request.Content),
            cancellationToken));

    /// <summary>
    /// Archives a conversation session.
    /// </summary>
    /// <param name="id">The conversation identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP POST /api/v1/Assistant/conversations/{id:guid}/archive. Requires authentication.</remarks>
/// <returns>The res    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>ponse is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="    /// <response code="200">The request succeeded and returned the new resource identifier.</response>200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="429">The request quota for this client has been exceeded.</response>
/// <response code="503">The shared rate-limit service is temporarily unavailable.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("conversations/{id:guid}/archive")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ArchiveConversation(
        Guid id,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new ArchiveConversationCommand(id),
            cancellationToken));

    /// <summary>
    /// Requests interactive conversational travel recommendations from the assistant.
    /// </summary>
    /// <param name="id">The conversation identifier.</param>
    /// <param name="request">Optional recommendation filters and inquiry prompt.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP POST /api/v1/Assistant/conversations/{id:guid}/recommendations. Requires authentication.</remarks>
/// <returns>The respons    /// <returns>The operation returns <c>200 OK</c> with the conversational recommendation representation on success.</returns>e is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200"    /// <response code="200">The request succeeded and returned the conversational recommendation representation.</response>>The request succeeded and returned the conversational recommendation data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="429">The request quota for this client has been exceeded.</response>
/// <response code="503">The shared rate-limit service is temporarily unavailable.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("conversations/{id:guid}/recommendations")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.ConversationalRecommendationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RequestRecommendations(
        Guid id,
        [FromBody] RequestRecommendationPromptRequest? request,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new RequestTravelRecommendationsCommand(
                id,
                request?.Prompt,
                request?.CityId,
                request?.CategoryId,
                request?.Limit ?? 3),
            cancellationToken));

    /// <summary>
    /// Updates or applies extracted travel requirements to an ongoing planning conversation.
    /// </summary>
    /// <param name="id">The conversation identifier.</param>
    /// <param name="request">Structured trip requirements payload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
/// <remarks>HTTP PUT /api/v1/Assistant/conversations/{id:guid}/requirements. Requires authentication.</remarks>
/// <returns>The response is    /// <returns>The operation returns <c>200 OK</c> with the trip requirements representation on success.</returns> <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200">The    /// <response code="200">The request succeeded and returned the trip requirements representation.</response> request succeeded and returned the trip requirements data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="429">The request quota for this client has been exceeded.</response>
/// <response code="503">The shared rate-limit service is temporarily unavailable.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPut("conversations/{id:guid}/requirements")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.TripRequirementsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateRequirements(
        Guid id,
        [FromBody] UpdateRequirementsRequest request,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new UpdateConversationRequirementsCommand(
                id,
                request.Country,
                request.DurationDays,
                request.Interests,
                request.BudgetAmount,
                request.BudgetCurrency,
                request.TravelStyle,
                request.TransportPreference),
            cancellationToken));
}
