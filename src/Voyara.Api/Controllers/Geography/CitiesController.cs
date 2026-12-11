using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Application.Geography.Commands.ActivateCity;
using Voyara.Application.Geography.Commands.CreateCity;
using Voyara.Application.Geography.Commands.DeactivateCity;
using Voyara.Application.Geography.Commands.UpdateCity;
using Voyara.Application.Geography.Queries.GetCities;
using Voyara.Application.Geography.Queries.GetCityById;

namespace Voyara.Api.Controllers.Geography;

[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/cities")]
public sealed class CitiesController : BaseApiController
{
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? countryId,
        [FromQuery] bool? isActive,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new GetCitiesQuery(countryId, isActive), cancellationToken));

    [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new GetCityByIdQuery(id), cancellationToken));

    [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        CreateCityCommand command,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(command, cancellationToken));

    [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateCityCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.Id)
            return BadRequest("Route ID does not match command ID.");

        return HandleResult(await Sender.Send(command, cancellationToken));
    }

    [HttpPatch("{id:guid}/activate")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Activate(
        Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new ActivateCityCommand(id), cancellationToken));

    [HttpPatch("{id:guid}/deactivate")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Deactivate(
        Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new DeactivateCityCommand(id), cancellationToken));
}
