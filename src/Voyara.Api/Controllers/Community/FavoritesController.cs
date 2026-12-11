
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
    [HttpPost("{destinationId:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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
    [HttpDelete("{destinationId:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMyFavorites(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetMyFavoritesQuery(page, pageSize),
            cancellationToken));
}
