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
/// <remarks>HTTP GET . No controller or action authorization attribute is applied.</remarks>
/// <param name="destinationId">Identifier of the destination addressed by the request.</param>
/// <param name="language">Language code used to select localized content.</param>
/// <param name="kind">Rule collection key; accepted values are culture, customs, and local-rules.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the destination culture rules representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the destination culture rules representation.</response>/// <response code="200">The request succeeded and returned the destination culture rules data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(global::Voyara.Application.CultureRules.DestinationCultureRulesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
