using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Application.Identity.Queries.GetCurrentUser;

namespace Voyara.Api.Controllers.Identity;

/// <summary>Endpoints about the authenticated account.</summary>
[Authorize(Policy = AuthorizationPolicies.Authenticated)]
[Route("api/v1/users")]
public sealed class UsersController : BaseApiController
{
    /// <summary>Returns the profile of the caller identified by the bearer token.</summary>
/// <remarks>HTTP GET /api/v1/users/me. Requires authentication.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the current user representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the current user representation.</response>/// <response code="200">The request succeeded and returned the current user data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("me")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.CurrentUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetCurrentUserQuery(), cancellationToken));
}
