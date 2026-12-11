using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Contracts.Guides;
using Voyara.Application.Guides.Commands.AcceptGuideRequest;
using Voyara.Application.Guides.Commands.CancelGuideRequest;
using Voyara.Application.Guides.Commands.CompleteGuideRequest;
using Voyara.Application.Guides.Commands.CreateGuideRequest;
using Voyara.Application.Guides.Commands.RejectGuideRequest;
using Voyara.Application.Guides.Queries.GetGuideRequestById;
using Voyara.Application.Guides.Queries.GetIncomingGuideRequests;
using Voyara.Application.Guides.Queries.GetMyGuideRequests;
using Voyara.Domain.Enums;

namespace Voyara.Api.Controllers.Guides
{

    /// <summary>Guide requests: tourists create, list and cancel; guides list incoming requests, accept, reject and complete.</summary>
    [ApiController]
    [Authorize]
    [Route("api/v1/guide-requests")]
    public sealed class GuideRequestsController : BaseApiController
    {
        /// <summary>Creates a request from the current tourist to a guide.</summary>
/// <remarks>HTTP POST /api/v1/guide-requests. Requires authentication.</remarks>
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
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> Create([FromBody] CreateGuideRequestRequest request, CancellationToken cancellationToken)
        {
            var result = await Sender.Send(
                new CreateGuideRequestCommand(
                    request.GuideProfileId, request.Date, request.StartTime, request.DurationHours,
                    request.PartySize, request.PreferredLanguage, request.SpecialRequirements),
                cancellationToken);

            return result.IsSuccess
                ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
                : HandleResult(result);
        }

        /// <summary>Lists the current tourist's requests, optionally filtered by status.</summary>
/// <remarks>HTTP GET /api/v1/guide-requests. Requires authentication.</remarks>
/// <param name="status">Optional status value used to filter or select the requested data.</param>
/// <param name="page">One-based page number to return.</param>
/// <param name="pageSize">Maximum number of items to include in a page.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with a collection of guide request list item records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of guide request list item records.</response>/// <response code="200">The request succeeded and returned the paged result&lt;guide request list item dto&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.DTOs.Guides.GuideRequestListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetMine(
            [FromQuery] RequestStatus? status,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default)
            => HandleResult(await Sender.Send(new GetMyGuideRequestsQuery(status, page, pageSize), cancellationToken));

        /// <summary>Lists the requests addressed to the current guide, optionally filtered by status.</summary>
/// <remarks>HTTP GET /api/v1/guide-requests/incoming. Requires authentication.</remarks>
/// <param name="status">Optional status value used to filter or select the requested data.</param>
/// <param name="page">One-based page number to return.</param>
/// <param name="pageSize">Maximum number of items to include in a page.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with a collection of guide request list item records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of guide request list item records.</response>/// <response code="200">The request succeeded and returned the paged result&lt;guide request list item dto&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("incoming")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.DTOs.Guides.GuideRequestListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetIncoming(
            [FromQuery] RequestStatus? status,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default)
            => HandleResult(await Sender.Send(new GetIncomingGuideRequestsQuery(status, page, pageSize), cancellationToken));

        /// <summary>Gets one request (tourist owner or addressed guide only).</summary>
/// <remarks>HTTP GET /api/v1/guide-requests/{id:guid}. Requires authentication.</remarks>
/// <param name="id">Identifier of the guide-request addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the guide request details representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the guide request details representation.</response>/// <response code="200">The request succeeded and returned the guide request details data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Guides.GuideRequestDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new GetGuideRequestByIdQuery(id), cancellationToken));

        /// <summary>Accepts a pending request; creates its session and chat thread.</summary>
/// <remarks>HTTP PUT /api/v1/guide-requests/{id:guid}/accept. Requires authentication.</remarks>
/// <param name="id">Identifier of the accept addressed by this operation.</param>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the guide request details representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the guide request details representation.</response>/// <response code="200">The request succeeded and returned the guide request details data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpPut("{id:guid}/accept")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Guides.GuideRequestDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> Accept(
            Guid id, [FromBody] AcceptGuideRequestRequest request, CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(
                new AcceptGuideRequestCommand(id, request.MeetingLocation, request.AgreedPrice, request.Currency),
                cancellationToken));

        /// <summary>Rejects a pending request with a reason.</summary>
/// <remarks>HTTP PUT /api/v1/guide-requests/{id:guid}/reject. Requires authentication.</remarks>
/// <param name="id">Identifier of the reject addressed by this operation.</param>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the guide request details representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the guide request details representation.</response>/// <response code="200">The request succeeded and returned the guide request details data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpPut("{id:guid}/reject")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Guides.GuideRequestDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> Reject(
            Guid id, [FromBody] RejectGuideRequestRequest request, CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new RejectGuideRequestCommand(id, request.Reason), cancellationToken));

        /// <summary>Cancels the current tourist's request.</summary>
/// <remarks>HTTP PUT /api/v1/guide-requests/{id:guid}/cancel. Requires authentication.</remarks>
/// <param name="id">Identifier of the cancel addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the guide request details representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the guide request details representation.</response>/// <response code="200">The request succeeded and returned the guide request details data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpPut("{id:guid}/cancel")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Guides.GuideRequestDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new CancelGuideRequestCommand(id), cancellationToken));

        /// <summary>Marks an accepted request as completed (guide only), which allows the tourist to review it.</summary>
/// <remarks>HTTP PUT /api/v1/guide-requests/{id:guid}/complete. Requires authentication.</remarks>
/// <param name="id">Identifier of the complete addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the guide request details representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the guide request details representation.</response>/// <response code="200">The request succeeded and returned the guide request details data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
        [HttpPut("{id:guid}/complete")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.Guides.GuideRequestDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
                public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
            => HandleResult(await Sender.Send(new CompleteGuideRequestCommand(id), cancellationToken));

    }
}
