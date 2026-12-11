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

[Authorize]
[Route("api/v1/notifications")]
public sealed class NotificationsController : BaseApiController
{
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMyNotifications(
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool? isRead = null,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetMyNotificationsQuery(page, pageSize, isRead),
            cancellationToken));

    [HttpPatch("{id:guid}/read")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> MarkAsRead(
        Guid id,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new MarkNotificationAsReadCommand(id),
            cancellationToken));

    [HttpPatch("read-all")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> MarkAllAsRead(
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new MarkAllNotificationsAsReadCommand(),
            cancellationToken));

    [HttpGet("preferences")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMyPreferences(
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new GetMyNotificationPreferencesQuery(),
            cancellationToken));

    [HttpPut("preferences")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdatePreference(
        UpdateNotificationPreferenceCommand command,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(command, cancellationToken));

    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpPost("send")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Send(
        SendNotificationCommand command,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(command, cancellationToken));
}