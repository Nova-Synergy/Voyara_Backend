using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Voyara.Api.Contracts.Guides;
using Voyara.Api.Hubs;
using Voyara.Application.Guides.Commands.SendChatMessage;
using Voyara.Application.Guides.Queries.GetChatMessages;

namespace Voyara.Api.Controllers.Guides
{
    /// <summary>Chat between the tourist and the guide of an accepted request.</summary>
    [ApiController]
    [Authorize]
    [Route("api/v1/chat-threads")]
    public sealed class ChatThreadsController : BaseApiController
    {
        private readonly IHubContext<ChatHub> _hub;

        public ChatThreadsController(IHubContext<ChatHub> hub) => _hub = hub;

        /// <summary>Sends a message. It is persisted first, then pushed to the thread's SignalR group.</summary>
/// <remarks>HTTP POST /api/v1/chat-threads/{id:guid}/messages. Requires authentication.</remarks>
/// <param name="id">Identifier of the message addressed by this operation.</param>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the chat message representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the chat message representation.</response>/// <response code="200">The request succeeded and returned the chat message data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpPost("{id:guid}/messages")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Guides.ChatMessageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> SendMessage(
            Guid id, [FromBody] SendChatMessageRequest request, CancellationToken cancellationToken)
        {
            var result = await Sender.Send(new SendChatMessageCommand(id, request.Text), cancellationToken);

            if (result.IsSuccess)
            {
                await _hub.Clients.Group(ChatHub.GroupName(id))
                    .SendAsync(ChatHub.ReceiveMessageEvent, result.Value, cancellationToken);
            }

            return HandleResult(result);
        }

        /// <summary>Lists a thread's messages, oldest first.</summary>
/// <remarks>HTTP GET /api/v1/chat-threads/{id:guid}/messages. Requires authentication.</remarks>
/// <param name="id">Identifier of the message addressed by this operation.</param>
/// <param name="page">One-based page number to return.</param>
/// <param name="pageSize">Maximum number of items to include in a page.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with a collection of chat message records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the requested identifier on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of chat message records.</response>/// <response code="200">The request succeeded and returned the paged result&lt;chat message dto&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("{id:guid}/messages")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.DTOs.Guides.ChatMessageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetMessages(
            Guid id,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50,
            CancellationToken cancellationToken = default)
            => HandleResult(await Sender.Send(new GetChatMessagesQuery(id, page, pageSize), cancellationToken));
    }

}
