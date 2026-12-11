using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Application.LocalInfo.Commands.CreateAwarenessArticle;
using Voyara.Application.LocalInfo.Commands.DeleteAwarenessArticle;
using Voyara.Application.LocalInfo.Commands.UpdateAwarenessArticle;
using Voyara.Application.LocalInfo.Queries.GetAwarenessArticleById;
using Voyara.Application.LocalInfo.Queries.GetAwarenessArticles;
using Voyara.Domain.Enums;

namespace Voyara.Api.Controllers.LocalInfo;

/// <summary>Public read and administrative write endpoints for destination awareness articles.</summary>
[Route("api/v1/awareness-articles")]
public sealed class AwarenessArticlesController : BaseApiController
{
/// <summary>Lists published awareness articles with paging and optional topic, status, and text filters.</summary>
/// <remarks>HTTP GET /api/v1/awareness-articles. No authentication is required.</remarks>
/// <param name="page">One-based page number to return.</param>
/// <param name="pageSize">Maximum number of items to include in a page.</param>
/// <param name="topic">Optional article topic used to filter the results.</param>
/// <param name="status">Optional status value used to filter or select the requested data.</param>
/// <param name="searchTerm">Optional text matched against article or destination content.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with a collection of awareness article records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of awareness article records.</response>/// <response code="200">The request succeeded and returned the paged result&lt;awareness article response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.DTOs.AwarenessArticleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? topic = null,
        [FromQuery] ContentStatus? status = null,
        [FromQuery] string? searchTerm = null,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetAwarenessArticlesQuery(page, pageSize, topic, status, searchTerm),
            cancellationToken));

/// <summary>Retrieves an awareness article by its identifier.</summary>
/// <remarks>HTTP GET /api/v1/awareness-articles/{id:guid}. No authentication is required.</remarks>
/// <param name="id">Identifier of the awareness-article addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
///     /// <returns>The operation returns <c>200 OK</c> with the awareness article representation on success.</returns><returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the awareness article representation.</response><response code="200">The request succeeded and returned the awareness article data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.AwarenessArticleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new GetAwarenessArticleByIdQuery(id),
            cancellationToken));

/// <summary>Creates an awareness article from the supplied article details.</summary>
/// <remarks>HTTP POST /api/v1/awareness-articles. Requires authentication and administrator authorization.</remarks>
/// <param name="command">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>urns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned the new resource identifier.</response>ponse code="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        CreateAwarenessArticleCommand command,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(command, cancellationToken));

/// <summary>Updates the specified awareness article.</summary>
/// <remarks>HTTP PUT /api/v1/awareness-articles/{id:guid}. Requires authentication and administrator authorization.</remarks>
/// <param name="id">Identifier of the awareness-article addressed by this operation.</param>
/// <param name="command">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <respons    /// <response code="200">The request succeeded and returned the new resource identifier.</response>e code="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateAwarenessArticleCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.Id)
            return BadRequest("Route ID does not match command ID.");

        return HandleResult(await Sender.Send(command, cancellationToken));
    }

/// <summary>Deletes the specified awareness article.</summary>
/// <remarks>HTTP DELETE /api/v1/awareness-articles/{id:guid}. Requires authentication and administrator authorization.</remarks>
/// <param name="id">Identifier of the awareness-article addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns>The    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns> response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response co    /// <response code="200">The request succeeded and returned the new resource identifier.</response>de="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new DeleteAwarenessArticleCommand(id),
            cancellationToken));
}