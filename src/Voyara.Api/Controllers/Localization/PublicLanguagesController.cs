using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Application.Localization.Queries.GetAllLanguages;

namespace Voyara.Api.Controllers.Localization;

/// <summary>Public language endpoints used by clients to offer a language picker.</summary>
[AllowAnonymous]
[Route("api/v1/languages")]
public sealed class PublicLanguagesController : BaseApiController
{
    /// <summary>Gets the supported languages with their writing direction.</summary>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetAllLanguagesQuery(), cancellationToken));
}
