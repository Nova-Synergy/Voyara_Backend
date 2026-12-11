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
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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
    [HttpGet("{languageCode}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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
    [HttpPut("{languageCode}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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
    [HttpDelete("{languageCode}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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