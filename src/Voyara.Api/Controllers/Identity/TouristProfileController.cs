using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.Identity;
using Voyara.Application.Identity.Commands.RemoveMyProfileImage;
using Voyara.Application.Identity.Commands.UpdateMyPreferences;
using Voyara.Application.Identity.Commands.UpdateMyTouristProfile;
using Voyara.Application.Identity.Commands.UploadMyProfileImage;
using Voyara.Application.Identity.Queries.GetAvailableInterests;
using Voyara.Application.Identity.Queries.GetMyProfileImage;
using Voyara.Application.Identity.Queries.GetMyTouristProfile;

namespace Voyara.Api.Controllers.Identity;

/// <summary>Profile, preferences and profile image endpoints of the signed-in tourist (F02).</summary>
[Authorize(Policy = AuthorizationPolicies.TouristOnly)]
[Route("api/v1/profile")]
public sealed class TouristProfileController : BaseApiController
{
    private const long MaxUploadRequestBytes = 6 * 1024 * 1024;

    /// <summary>Gets the profile and preferences of the current tourist.</summary>
/// <remarks>HTTP GET /api/v1/profile. Requires authentication and tourist authorization.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with the tourist profile representation on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned the tourist profile representation.</response>/// <response code="200">The request succeeded and returned the tourist profile data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.TouristProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetMyTouristProfileQuery(), cancellationToken));

    /// <summary>Updates the display name and nationality of the current tourist.</summary>
/// <remarks>HTTP PUT /api/v1/profile. Requires authentication and tourist authorization.</remarks>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
///     /// <returns>The operation returns <c>200 OK</c> with the tourist profile representation on success.</returns><returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the tourist profile representation.</response><response code="200">The request succeeded and returned the tourist profile data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPut]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.TouristProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(UpdateTouristProfileRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new UpdateMyTouristProfileCommand(request.FullName, request.NationalityCode),
            cancellationToken));

    /// <summary>Lists the interests the tourist can choose from.</summary>
/// <remarks>HTTP GET /api/v1/profile/interests. Requires authentication and tourist authorization.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with a collection of interest records on success.</returns>urns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned a collection of interest records.</response>ponse code="200">The request succeeded and returned the i read only list&lt;interest response&gt; data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("interests")]
    [ProducesResponseType(typeof(IReadOnlyList<global::Voyara.Application.DTOs.InterestResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetInterests(CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetAvailableInterestsQuery(), cancellationToken));

    /// <summary>Replaces the preferred language, budget and interests of the current tourist.</summary>
/// <remarks>HTTP PUT /api/v1/profile/preferences. Requires authentication and tourist authorization.</remarks>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns    /// <returns>The operation returns <c>200 OK</c> with the tourist profile representation on success.</returns>>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <respons    /// <response code="200">The request succeeded and returned the tourist profile representation.</response>e code="200">The request succeeded and returned the tourist profile data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPut("preferences")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.TouristProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdatePreferences(
        UpdateTouristPreferencesRequest request,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new UpdateMyPreferencesCommand(request.PreferredLanguage, request.Budget, request.InterestCodes ?? Array.Empty<string>()),
            cancellationToken));

    /// <summary>Streams the stored profile image of the current tourist.</summary>
/// <remarks>HTTP GET /api/v1/profile/photo. Requires authentication and tourist authorization.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns>The    /// <returns>The operation returns <c>200 OK</c> with image file content on success.</returns> response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response co    /// <response code="200">The request succeeded and returned image file content.</response>de="200">The request succeeded and returned the requested image file.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("photo")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPhoto(CancellationToken cancellationToken)
    {
        var result = await Sender.Send(new GetMyProfileImageQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return HandleResult(result);
        }

        return File(result.Value.Content, result.Value.ContentType);
    }

    /// <summary>Sets or replaces the profile image (JPEG, PNG or WebP, up to 5 MB).</summary>
/// <remarks>HTTP PUT /api/v1/profile/photo. Requires authentication and tourist authorization.</remarks>
/// <param name="file">Image file uploaded for the authenticated user profile.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns>The res    /// <returns>The operation returns <c>200 OK</c> with the requested text value on success.</returns>ponse is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="    /// <response code="200">The request succeeded and returned the requested text value.</response>200">The request succeeded and returned the string data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPut("photo")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadRequestBytes)]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UploadPhoto(IFormFile file, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();

        return HandleResult(await Sender.Send(
            new UploadMyProfileImageCommand(stream, file.ContentType, file.Length),
            cancellationToken));
    }

    /// <summary>Removes the profile image of the current tourist.</summary>
/// <remarks>HTTP DELETE /api/v1/profile/photo. Requires authentication and tourist authorization.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns>The respons    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>e is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200"    /// <response code="200">The request succeeded and returned the new resource identifier.</response>>The request succeeded and returned the data data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpDelete("photo")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeletePhoto(CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new RemoveMyProfileImageCommand(), cancellationToken));
}
