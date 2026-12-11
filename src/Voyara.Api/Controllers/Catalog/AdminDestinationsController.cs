using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Application.Catalog.Commands.ArchiveDestination;
using Voyara.Application.Catalog.Commands.CreateDestination;
using Voyara.Application.Catalog.Commands.PublishDestination;
using Voyara.Application.Catalog.Commands.UpdateDestination;

namespace Voyara.Api.Controllers.Catalog;

/// <summary>Admin lifecycle endpoints for destinations (Catalog reference slice).</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/[controller]")]
public sealed class AdminDestinationsController : BaseApiController
{
    [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        CreateDestinationCommand command,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateDestinationCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.Id)
            return BadRequest("Route ID does not match command ID.");

        return HandleResult(await Sender.Send(command, cancellationToken));
    }

    /// <summary>Publishes a draft destination.</summary>
    [HttpPost("{id:guid}/publish")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Publish(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new PublishDestinationCommand(id), cancellationToken));

    /// <summary>Archives a destination.</summary>
    [HttpPost("{id:guid}/archive")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ArchiveDestinationCommand(id), cancellationToken));
}