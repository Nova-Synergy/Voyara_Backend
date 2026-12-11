using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.Community;
using Voyara.Application.Community.Commands.ApprovePlaceSuggestion;
using Voyara.Application.Community.Commands.ConvertApprovedSuggestionToDraft;
using Voyara.Application.Community.Commands.RejectPlaceSuggestion;
using Voyara.Application.Community.Queries.GetPlaceSuggestions;
using Voyara.Domain.Enums;

namespace Voyara.Api.Controllers.Community;

/// <summary>Administrator endpoints for reviewing and converting place suggestions.</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/place-suggestions")]
public sealed class AdminPlaceSuggestionsController : BaseApiController
{
    /// <summary>Lists suggestions for moderation, optionally filtered by status.</summary>
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> List(
        [FromQuery] SuggestionStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(new GetPlaceSuggestionsQuery(status, page, pageSize), cancellationToken));

    /// <summary>Approves a pending suggestion.</summary>
    [HttpPost("{id:guid}/approve")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ApprovePlaceSuggestionCommand(id), cancellationToken));

    /// <summary>Rejects a pending suggestion with a required reason.</summary>
    [HttpPost("{id:guid}/reject")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Reject(
        Guid id,
        [FromBody] RejectPlaceSuggestionRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new RejectPlaceSuggestionCommand(id, request.Reason), cancellationToken));

    /// <summary>Creates a draft destination from an approved suggestion.</summary>
    [HttpPost("{id:guid}/convert-to-draft")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConvertToDraft(
        Guid id,
        [FromBody] ConvertApprovedSuggestionToDraftRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ConvertApprovedSuggestionToDraftCommand(
            id, request.CityId, request.CategoryId, request.EstimatedVisitMinutes), cancellationToken));
}
