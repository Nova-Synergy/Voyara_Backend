using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.Identity;
using Voyara.Api.RateLimiting;
using Voyara.Application.Identity.Commands.ChangeMyPassword;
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

    /// <summary>Changes the password of the caller identified by the bearer token.</summary>
    /// <remarks>HTTP PUT /api/v1/users/me/password. Requires authentication. All refresh tokens are revoked.</remarks>
    /// <param name="request">Current password, new password and its confirmation.</param>
    /// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <response code="204">The password was changed.</response>
    /// <response code="400">A field is missing or invalid, or the current password is wrong.</response>
    /// <response code="401">Authentication is required to access this endpoint.</response>
    /// <response code="409">The account changed while saving.</response>
    /// <response code="429">Too many attempts.</response>
    [HttpPut("me/password")]
    [DistributedRateLimit("password-change", permitLimit: 5, windowSeconds: 60, partitionByUser: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new ChangeMyPasswordCommand(request.CurrentPassword, request.NewPassword, request.ConfirmNewPassword),
            cancellationToken);

        return result.IsSuccess ? NoContent() : HandleResult(result);
    }
}
