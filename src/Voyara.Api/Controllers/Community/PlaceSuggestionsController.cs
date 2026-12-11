using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.Community;
using Voyara.Application.Community.Commands.CreatePlaceSuggestion;
using Voyara.Application.Community.Commands.DeletePlaceSuggestion;
using Voyara.Application.Community.Commands.UpdatePlaceSuggestion;
using Voyara.Application.Community.Queries.GetMyPlaceSuggestions;
using Voyara.Application.Community.Queries.GetPlaceSuggestionById;

namespace Voyara.Api.Controllers.Community;

/// <summary>Tourist endpoints for submitting and managing place suggestions.</summary>
[Authorize(Policy = AuthorizationPolicies.TouristOnly)]
[Route("api/v1/place-suggestions")]
public sealed class PlaceSuggestionsController : BaseApiController
{
    /// <summary>Lists the current tourist's suggestions.</summary>
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(new GetMyPlaceSuggestionsQuery(page, pageSize), cancellationToken));

    /// <summary>Gets one of the current tourist's suggestions.</summary>
    [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetPlaceSuggestionByIdQuery(id), cancellationToken));

    /// <summary>Submits a place suggestion for moderation.</summary>
    [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        [FromBody] CreatePlaceSuggestionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(new CreatePlaceSuggestionCommand(
            request.Name, request.Description, request.Latitude, request.Longitude, request.Reason), cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value }, new { id = result.Value })
            : HandleResult(result);
    }

    /// <summary>Updates a pending suggestion owned by the current tourist.</summary>
    [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdatePlaceSuggestionRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new UpdatePlaceSuggestionCommand(
            id, request.Name, request.Description, request.Latitude, request.Longitude, request.Reason), cancellationToken));

    /// <summary>Deletes a suggestion owned by the current tourist.</summary>
    [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new DeletePlaceSuggestionCommand(id), cancellationToken));
}
