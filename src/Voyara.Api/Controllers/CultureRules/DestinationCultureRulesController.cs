using Microsoft.AspNetCore.Mvc;
using Voyara.Application.CultureRules;
using Voyara.Application.CultureRules.Queries;

namespace Voyara.Api.Controllers.CultureRules;

/// <summary>Public retrieval of the culture, customs and local rules of a destination.</summary>
[Route("api/v1/destinations/{destinationId:guid}/culture-rules")]
public sealed class DestinationCultureRulesController : BaseApiController
{
    /// <summary>
    /// Gets the rules that apply to a published destination (destination, city and country rules), grouped as
    /// culture, customs and local rules. <paramref name="kind"/> optionally limits the result to one group
    /// (<c>culture</c>, <c>customs</c> or <c>local-rules</c>).
    /// </summary>
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Get(
        Guid destinationId,
        [FromQuery] string? language,
        [FromQuery] string? kind,
        CancellationToken cancellationToken)
    {
        RuleKind? parsedKind = null;
        if (!string.IsNullOrWhiteSpace(kind))
        {
            if (!RuleKinds.TryParseRoute(kind, out var value))
            {
                return BadRequest("kind must be culture, customs or local-rules.");
            }

            parsedKind = value;
        }

        return HandleResult(await Sender.Send(
            new GetDestinationCultureRulesQuery(destinationId, language, parsedKind), cancellationToken));
    }
}
