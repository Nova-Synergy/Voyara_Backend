using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Contracts.Identity;
using Voyara.Api.RateLimiting;
using Voyara.Application.DTOs;
using Voyara.Application.Identity.Commands.ForgotPassword;
using Voyara.Application.Identity.Commands.Login;
using Voyara.Application.Identity.Commands.Logout;
using Voyara.Application.Identity.Commands.RefreshAccessToken;
using Voyara.Application.Identity.Commands.RegisterUser;
using Voyara.Application.Identity.Commands.ResetPassword;

namespace Voyara.Api.Controllers.Identity;

/// <summary>Anonymous authentication endpoints: registration, login, token rotation and logout.</summary>
[AllowAnonymous]
[DistributedRateLimit("auth", permitLimit: 20, windowSeconds: 60)]
[Route("api/v1/auth")]
public sealed class AuthController : BaseApiController
{
    /// <summary>Registers a new tourist account.</summary>
/// <remarks>HTTP POST /api/v1/auth/register. No authentication is required.</remarks>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>201 Created</c> with the registered user representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="201">The resource was created and the registered user representation is returned.</response>/// <response code="201">The resource was created and its representation is returned.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="429">The request quota for this client has been exceeded.</response>
/// <response code="503">The shared rate-limit service is temporarily unavailable.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("register")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.RegisteredUserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await Sender.Send(
            new RegisterUserCommand(request.FullName, request.Email, request.Password),
            cancellationToken);

        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, result.Value)
            : HandleResult(result);
    }

    /// <summary>Logs in with e-mail and password and returns an access/refresh token pair.</summary>
/// <remarks>HTTP POST /api/v1/auth/login. No authentication is required.</remarks>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
///     /// <returns>The operation returns <c>200 OK</c> with the auth tokens representation on success.</returns><returns>The response is <c>201 Created</c> and contains the created resource or its identifier on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the auth tokens representation.</response><response code="200">The request succeeded and returned the auth tokens data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="429">The request quota for this client has been exceeded.</response>
/// <response code="503">The shared rate-limit service is temporarily unavailable.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.AuthTokensResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new LoginCommand(request.Email, request.Password), cancellationToken));

    /// <summary>Exchanges a refresh token for a new token pair (the old refresh token is revoked).</summary>
/// <remarks>HTTP POST /api/v1/auth/refresh. No authentication is required.</remarks>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="429">The request quota for this client has been exceeded.</response>
/// <response code="503">The shared rate-limit service is temporarily unavailable.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.AuthTokensResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Refresh(RefreshTokenRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new RefreshAccessTokenCommand(request.RefreshToken), cancellationToken));

    /// <summary>Ends the session by revoking its refresh token.</summary>
/// <remarks>HTTP POST /api/v1/auth/logout. No authentication is required.</remarks>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="429">The request quota for this client has been exceeded.</response>
/// <response code="503">The shared rate-limit service is temporarily unavailable.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Logout(LogoutRequest request, CancellationToken cancellationToken)
    {
        var result = await Sender.Send(new LogoutCommand(request.RefreshToken), cancellationToken);

        return result.IsSuccess ? NoContent() : HandleResult(result);
    }

    /// <summary>Sends a password-reset link to the e-mail address when an active account uses it.</summary>
    /// <remarks>
    /// HTTP POST /api/v1/auth/forgot-password. No authentication is required. The answer is the same whether or not
    /// the address belongs to an account, so it cannot be used to discover registered e-mail addresses.
    /// </remarks>
    /// <param name="request">Body containing the account e-mail address.</param>
    /// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <response code="200">The request was accepted; a link is e-mailed when the account exists.</response>
    /// <response code="400">The e-mail address is missing or malformed.</response>
    /// <response code="429">Too many reset requests from this client.</response>
    /// <response code="500">Password reset e-mail is not configured or unavailable on the server.</response>
    [HttpPost("forgot-password")]
    [DistributedRateLimit("auth-forgot-password", permitLimit: 5, windowSeconds: 300)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ForgotPasswordCommand(request.Email), cancellationToken));

    /// <summary>Sets a new password using the token from the reset e-mail and ends all existing sessions.</summary>
    /// <remarks>HTTP POST /api/v1/auth/reset-password. No authentication is required; the token is the proof of ownership.</remarks>
    /// <param name="request">Body containing the reset token and the new password.</param>
    /// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <response code="200">The password was changed.</response>
    /// <response code="400">The token is invalid, expired or already used, or the new password breaks the password rules.</response>
    /// <response code="429">Too many attempts from this client.</response>
    /// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("reset-password")]
    [DistributedRateLimit("auth-reset-password", permitLimit: 10, windowSeconds: 300)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ResetPasswordCommand(request.Token, request.NewPassword), cancellationToken));
}
