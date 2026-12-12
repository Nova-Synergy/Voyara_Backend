using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Application.AiAssistant.Queries.GetAdminAiMetrics;
using Voyara.Application.DTOs;

namespace Voyara.Api.Controllers.AiAssistant;

/// <summary>Read-only AI monitoring based on persisted assistant conversations and messages.</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/ai")]
public sealed class AdminAiMonitoringController : BaseApiController
{
    /// <summary>Returns privacy-preserving aggregate metrics; message content and user identities are excluded.</summary>
    [HttpGet("metrics")]
    [ProducesResponseType(typeof(AiMonitoringMetricsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMetrics(CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetAdminAiMetricsQuery(), cancellationToken));
}
