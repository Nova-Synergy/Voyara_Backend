using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Application.Notifications.Commands.MarkAllNotificationsAsRead;
using Voyara.Application.Notifications.Commands.MarkNotificationAsRead;
using Voyara.Application.Notifications.Commands.SendNotification;
using Voyara.Application.Notifications.Commands.UpdateNotificationPreference;
using Voyara.Application.Notifications.Queries.GetMyNotificationPreferences;
using Voyara.Application.Notifications.Queries.GetMyNotifications;

namespace Voyara.Api.Controllers.Notifications;

/// <summary>Endpoints for reading and managing the authenticated user’s notifications and preferences.</summary>
[Authorize]
[Route("api/v1/notifications")]
public sealed class NotificationsController : BaseApiController
{
/// <summary>Lists notifications for the authenticated user, with paging and an optional read-state filter.</summary>
/// <remarks>HTTP GET /api/v1/notifications. Requires authentication.</remarks>
/// <param name="page">One-based page number to return.</param>
/// <param name="pageSize">Maximum number of items to include in a page.</param>
/// <param name="isRead">Optional filter that selects read or unread notifications.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with a collection of notification records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of notification records.</response>/// <response code="200">The request succeeded and returned the paged result&lt;notification response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.DTOs.NotificationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMyNotifications(
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool? isRead = null,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetMyNotificationsQuery(page, pageSize, isRead),
            cancellationToken));

/// <summary>Marks the specified notification as read for the authenticated user.</summary>
/// <remarks>HTTP PATCH /api/v1/notifications/{id:guid}/read. Requires authentication.</remarks>
/// <param name="id">Identifier of the read addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
///     /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns><returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the new resource identifier.</response><response code="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPatch("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> MarkAsRead(
        Guid id,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new MarkNotificationAsReadCommand(id),
            cancellationToken));

/// <summary>Marks all notifications for the authenticated user as read.</summary>
/// <remarks>HTTP PATCH /api/v1/notifications/read-all. Requires authentication.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>urns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned the new resource identifier.</response>ponse code="200">The request succeeded and returned the data data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPatch("read-all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> MarkAllAsRead(
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new MarkAllNotificationsAsReadCommand(),
            cancellationToken));

/// <summary>Lists the authenticated user’s notification delivery preferences.</summary>
/// <remarks>HTTP GET /api/v1/notifications/preferences. Requires authentication.</remarks>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns    /// <returns>The operation returns <c>200 OK</c> with a collection of notification preference records on success.</returns>>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <respons    /// <response code="200">The request succeeded and returned a collection of notification preference records.</response>e code="200">The request succeeded and returned the i read only list&lt;notification preference response&gt; data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("preferences")]
    [ProducesResponseType(typeof(IReadOnlyList<global::Voyara.Application.DTOs.NotificationPreferenceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMyPreferences(
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new GetMyNotificationPreferencesQuery(),
            cancellationToken));

/// <summary>Updates one notification delivery preference for the authenticated user.</summary>
/// <remarks>HTTP PUT /api/v1/notifications/preferences. Requires authentication.</remarks>
/// <param name="command">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns>The    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns> response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response co    /// <response code="200">The request succeeded and returned the new resource identifier.</response>de="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPut("preferences")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdatePreference(
        UpdateNotificationPreferenceCommand command,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(command, cancellationToken));

/// <summary>Creates and dispatches an administrative notification.</summary>
/// <remarks>HTTP POST /api/v1/notifications/send. Requires authentication and administrator authorization.</remarks>
/// <param name="command">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns>The res    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>ponse is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="    /// <response code="200">The request succeeded and returned the new resource identifier.</response>200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpPost("send")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Send(
        SendNotificationCommand command,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(command, cancellationToken));
}