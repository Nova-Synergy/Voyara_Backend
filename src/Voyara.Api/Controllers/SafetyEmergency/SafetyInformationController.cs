using Microsoft.AspNetCore.Mvc;
using Voyara.Application.SafetyEmergency.Queries;

namespace Voyara.Api.Controllers.SafetyEmergency;

/// <summary>Public retrieval of safety information (F23-04).</summary>
[Route("api/v1")]
public sealed class SafetyInformationController : BaseApiController
{
    /// <summary>
    /// Gets the safety information of a published destination: emergency numbers of the destination, its city and its
    /// country (destination first), the embassies in its country (optionally only <paramref name="nationality"/>, an ISO
    /// 3166-1 alpha-2 code), and the safety guides.
    /// </summary>
    [HttpGet("destinations/{destinationId:guid}/safety")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetDestinationSafety(
        Guid destinationId, [FromQuery] string? nationality, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetDestinationSafetyQuery(destinationId, nationality), cancellationToken));

    /// <summary>Lists safety guides ordered by title. Pages start at 1.</summary>
    [HttpGet("safety-guides")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ListGuides(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(new ListSafetyGuidesQuery(search, page, pageSize), cancellationToken));

    /// <summary>Gets one safety guide with its steps.</summary>
    [HttpGet("safety-guides/{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetGuide(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetSafetyGuideByIdQuery(id), cancellationToken));
}
