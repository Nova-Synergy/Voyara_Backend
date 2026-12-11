using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.SafetyEmergency;
using Voyara.Application.SafetyEmergency.Commands;
using Voyara.Application.SafetyEmergency.Queries;
using Voyara.Domain.Enums;

namespace Voyara.Api.Controllers.SafetyEmergency;

/// <summary>Admin CRUD for safety information (safety guides).</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/safety-guides")]
public sealed class AdminSafetyGuidesController : BaseApiController
{
    /// <summary>Lists safety guides. Pages start at 1.</summary>
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> List(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(new ListSafetyGuidesQuery(search, page, pageSize), cancellationToken));

    /// <summary>Gets one safety guide.</summary>
    [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetSafetyGuideByIdQuery(id), cancellationToken));

    /// <summary>Creates a safety guide.</summary>
    [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(SafetyGuideRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new CreateSafetyGuideCommand(request.Title, request.Steps), cancellationToken));

    /// <summary>Replaces the title and the steps of a safety guide.</summary>
    [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(Guid id, SafetyGuideRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new UpdateSafetyGuideCommand(id, request.Title, request.Steps), cancellationToken));

    /// <summary>Deletes a safety guide (soft delete).</summary>
    [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new DeleteSafetyGuideCommand(id), cancellationToken));
}

/// <summary>Admin CRUD for emergency information (embassy and consulate contacts).</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/embassies")]
public sealed class AdminEmbassyContactsController : BaseApiController
{
    /// <summary>Lists embassy contacts, optionally by host country or represented nationality (ISO codes). Pages start at 1.</summary>
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> List(
        [FromQuery] string? hostCountryCode, [FromQuery] string? nationalityCode,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(new ListEmbassyContactsQuery(hostCountryCode, nationalityCode, page, pageSize), cancellationToken));

    /// <summary>Gets one embassy contact.</summary>
    [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetEmbassyContactByIdQuery(id), cancellationToken));

    /// <summary>Creates an embassy contact.</summary>
    [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(CreateEmbassyContactRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new CreateEmbassyContactCommand(
                request.Name, request.HostCountryCode, request.RepresentedNationalityCode, request.PhoneNumber, request.Address),
            cancellationToken));

    /// <summary>Changes the name, phone number and address of an embassy contact.</summary>
    [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(Guid id, UpdateEmbassyContactRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new UpdateEmbassyContactCommand(id, request.Name, request.PhoneNumber, request.Address), cancellationToken));

    /// <summary>Deletes an embassy contact (soft delete).</summary>
    [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new DeleteEmbassyContactCommand(id), cancellationToken));
}

/// <summary>Admin management of emergency contacts (numbers of a country, a city or a destination).</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/emergency-contacts")]
public sealed class AdminEmergencyContactsController : BaseApiController
{
    /// <summary>Lists emergency contacts with optional filters. Pages start at 1.</summary>
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> List(
        [FromQuery] EmergencyType? type, [FromQuery] ScopeType? scopeType, [FromQuery] string? scopeId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(new ListEmergencyContactsQuery(type, scopeType, scopeId, page, pageSize), cancellationToken));

    /// <summary>Gets one emergency contact.</summary>
    [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetEmergencyContactByIdQuery(id), cancellationToken));

    /// <summary>Creates an emergency contact. The target country, city or destination must exist.</summary>
    [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(CreateEmergencyContactRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new CreateEmergencyContactCommand(
                request.Type, request.ScopeType, request.ScopeId, request.Name, request.PhoneNumber, request.Notes),
            cancellationToken));

    /// <summary>Changes the type, name, phone number and notes of an emergency contact.</summary>
    [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(Guid id, UpdateEmergencyContactRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new UpdateEmergencyContactCommand(id, request.Type, request.Name, request.PhoneNumber, request.Notes), cancellationToken));

    /// <summary>Deletes an emergency contact (soft delete).</summary>
    [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new DeleteEmergencyContactCommand(id), cancellationToken));
}
