using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Voyara.Api.Authorization;
using Voyara.Api.Controllers;
using Voyara.Application.DTOs;
using Voyara.Application.Localization.Commands.CreateLanguage;
using Voyara.Application.Localization.Commands.UpdateLanguage;
using Voyara.Application.Localization.Commands.DeleteLanguage;
using Voyara.Application.Localization.Queries.GetAllLanguages;
using Voyara.Application.Localization.Queries.GetLanguageByCode;

namespace Voyara.Api.Controllers.Localization;

/// <summary>Admin endpoints for managing supported languages.</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/languages")]
public sealed class LanguagesController : BaseApiController
{
    /// <summary>Gets every supported language.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<LanguageResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new GetAllLanguagesQuery(), cancellationToken);

        return HandleResult(result);
    }

    /// <summary>Gets a language by code.</summary>
    [HttpGet("{code}")]
    [ProducesResponseType(typeof(LanguageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetByCode(
        string code,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new GetLanguageByCodeQuery(code), cancellationToken);

        return HandleResult(result);
    }

    /// <summary>Adds a language and returns its code.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        CreateLanguageCommand command,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(command, cancellationToken);

        return HandleResult(result);
    }

    /// <summary>Changes the name and writing direction of a language.</summary>
    [HttpPut("{code}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(
        string code,
        UpdateLanguageCommand command,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(
            code, command.Code,
            StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Route code does not match command code.");
        }

        var result = await Sender.Send(command, cancellationToken);

        return HandleResult(result);
    }

    /// <summary>Removes a language that is not the default one and has no translations.</summary>
    [HttpDelete("{code}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(
        string code,
        CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new DeleteLanguageCommand(code), cancellationToken);

        return HandleResult(result);
    }
}