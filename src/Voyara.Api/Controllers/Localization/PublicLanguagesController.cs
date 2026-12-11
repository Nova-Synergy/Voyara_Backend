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
/// <remarks>HTTP GET /api/v1/languages. No authentication is required.</remarks>
    /// <returns>The operation returns <c>200 OK</c> with a collection of language records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of language records.</response>/// <response code="200">The request succeeded and returned the i read only list&lt;language&gt; data.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<global::Voyara.Domain.Entities.Localization.Language>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetAllLanguagesQuery(), cancellationToken));
}
