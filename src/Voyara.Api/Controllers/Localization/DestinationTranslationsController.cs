using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Voyara.Api.Authorization;
using Voyara.Application.Localization.Commands.SetDestinationTranslation;
using Voyara.Application.Localization.Commands.RemoveDestinationTranslation;
using Voyara.Application.Localization.Queries.GetDestinationTranslations;
using Voyara.Application.Localization.Queries.GetDestinationTranslationByLanguage;

namespace Voyara.Api.Controllers.Localization;

/// <summary>Admin endpoints for the translations of a destination.</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/destinations/{destinationId:guid}/translations")]
public sealed class DestinationTranslationsController : BaseApiController
{
    /// <summary>Gets all translations of a destination.</summary>
/// <remarks>HTTP GET . No controller or action authorization attribute is applied.</remarks>
/// <param name="destinationId">Identifier of the destination addressed by the request.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with a collection of destination translation records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of destination translation records.</response>/// <response code="200">The request succeeded and returned the i read only list&lt;destination translation response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<global::Voyara.Application.DTOs.DestinationTranslationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(
        Guid destinationId,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new GetDestinationTranslationsQuery(destinationId),
            cancellationToken);

        return HandleResult(result);
    }

    /// <summary>Gets the translation of a destination in one language, without fallback.</summary>
/// <remarks>HTTP GET /{languageCode}. No controller or action authorization attribute is applied.</remarks>
/// <param name="destinationId">Identifier of the destination addressed by the request.</param>
/// <param name="languageCode">Language code identifying the translation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
///     /// <returns>The operation returns <c>200 OK</c> with the destination translation representation on success.</returns><returns>The response is <c>200 OK</c> and contains a collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the destination translation representation.</response><response code="200">The request succeeded and returned the destination translation data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{languageCode}")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.DestinationTranslationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetByLanguage(
        Guid destinationId,
        string languageCode,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new GetDestinationTranslationByLanguageQuery(destinationId, languageCode),
            cancellationToken);

        return HandleResult(result);
    }

    /// <summary>Adds or replaces the translation of a destination.</summary>
/// <remarks>HTTP PUT /{languageCode}. No controller or action authorization attribute is applied.</remarks>
/// <param name="destinationId">Identifier of the destination addressed by the request.</param>
/// <param name="languageCode">Language code identifying the translation.</param>
/// <param name="command">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>urns>The response is <c>200 OK</c> and contains a collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned the new resource identifier.</response>ponse code="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPut("{languageCode}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> SetTranslation(
        Guid destinationId,
        string languageCode,
        SetDestinationTranslationCommand command,
        CancellationToken cancellationToken)
    {
        if (destinationId != command.DestinationId ||
            !string.Equals(languageCode, command.LanguageCode,
                StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Route values do not match command values.");
        }

        var result = await Sender.Send(command, cancellationToken);

        return HandleResult(result);
    }

    /// <summary>Removes a translation; the last one cannot be removed.</summary>
/// <remarks>HTTP DELETE /{languageCode}. No controller or action authorization attribute is applied.</remarks>
/// <param name="destinationId">Identifier of the destination addressed by the request.</param>
/// <param name="languageCode">Language code identifying the translation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>>The response is <c>200 OK</c> and contains a collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <respons    /// <response code="200">The request succeeded and returned the new resource identifier.</response>e code="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpDelete("{languageCode}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RemoveTranslation(
        Guid destinationId,
        string languageCode,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new RemoveDestinationTranslationCommand(
                destinationId, languageCode),
            cancellationToken);

        return HandleResult(result);
    }
}