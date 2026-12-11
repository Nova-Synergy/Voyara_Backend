using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Application.LocalInfo.Commands.CreateAwarenessArticle;
using Voyara.Application.LocalInfo.Commands.DeleteAwarenessArticle;
using Voyara.Application.LocalInfo.Commands.UpdateAwarenessArticle;
using Voyara.Application.LocalInfo.Queries.GetAwarenessArticleById;
using Voyara.Application.LocalInfo.Queries.GetAwarenessArticles;
using Voyara.Domain.Enums;

namespace Voyara.Api.Controllers.LocalInfo;

[Route("api/v1/awareness-articles")]
public sealed class AwarenessArticlesController : BaseApiController
{
    [AllowAnonymous]
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? topic = null,
        [FromQuery] ContentStatus? status = null,
        [FromQuery] string? searchTerm = null,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new GetAwarenessArticlesQuery(page, pageSize, topic, status, searchTerm),
            cancellationToken));

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new GetAwarenessArticleByIdQuery(id),
            cancellationToken));

    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        CreateAwarenessArticleCommand command,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(command, cancellationToken));

    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateAwarenessArticleCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.Id)
            return BadRequest("Route ID does not match command ID.");

        return HandleResult(await Sender.Send(command, cancellationToken));
    }

    [Authorize(Policy = AuthorizationPolicies.AdminOnly)]
    [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new DeleteAwarenessArticleCommand(id),
            cancellationToken));
}