
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Application.Community.Commands.AddFavorite;
using Voyara.Application.Community.Commands.RemoveFavorite;
using Voyara.Application.Community.Queries.GetMyFavorites;

namespace Voyara.Api.Controllers.Community;

/// <summary>
/// Endpoints for managing the authenticated tourist's favorite destinations (F09).
/// </summary>
[Authorize(Policy = AuthorizationPolicies.TouristOnly)]
[Route("api/v1/favorites")]
public sealed class FavoritesController : BaseApiController
{
    /// <summary>
    /// Adds a destination to the current tourist's favorites.
    /// Restores the favorite if it was previously removed.
    /// </summary>
    /// <param name="destinationId">Identifier of the destination to favorite.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
/// <remarks>HTTP POST /api/v1/favorites/{destinationId:guid}. Requires authentication and tourist authorization.</remarks>
    /// <returns>The operation returns <c>200 OK</c> with the resource identifier on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the resource identifier.</response>/// <response code="200">The request succeeded and returned the guid data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("{destinationId:guid}")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Add(
        Guid destinationId,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new AddFavoriteCommand(destinationId),
            cancellationToken));

    /// <summary>
    /// Removes a destination from the current tourist's favorites.
    /// </summary>
    /// <param name="destinationId">Identifier of the destination to remove.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
/// <remarks>HTTP DELETE /api/v1/favorites/{destinationId:guid}. Requires authentication and tourist authorization.</remarks>
///     /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns><returns>The response is <c>200 OK</c> and contains the requested identifier on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the new resource identifier.</response><response code="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpDelete("{destinationId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Remove(
        Guid destinationId,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new RemoveFavoriteCommand(destinationId),
            cancellationToken));

    /// <summary>
    /// Retrieves the current tourist's favorite destinations using pagination.
    /// </summary>
    /// <param name="page">The 1-based page number. Defaults to 1.</param>
    /// <param name="pageSize">The number of items per page. Defaults to 10.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
/// <remarks>HTTP GET /api/v1/favorites. Requires authentication and tourist authorization.</remarks>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with a collection of favorite records on success.</returns>urns>The response is <c>200 OK</c> and contains the requested identifier on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned a collection of favorite records.</response>ponse code="200">The request succeeded and returned the paged result&lt;favorite response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.Community.DTOs.FavoriteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMyFavorites(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetMyFavoritesQuery(page, pageSize),
            cancellationToken));
}
