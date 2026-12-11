using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Application.Currency.Commands.ClearExchangeRateCache;
using Voyara.Application.Currency.Queries.GetCachedExchangeRates;

namespace Voyara.Api.Controllers.Currency;

/// <summary>Admin endpoints for the exchange rate cache.</summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/exchange-rates/cache")]
public sealed class ExchangeRateCacheController : BaseApiController
{
    /// <summary>Lists the cached rates.</summary>
    /// <param name="cancellationToken">Token that cancels the request.</param>
/// <remarks>HTTP GET /api/v1/admin/exchange-rates/cache. Requires authentication and administrator authorization.</remarks>
    /// <returns>The operation returns <c>200 OK</c> with a collection of cached exchange rate records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of cached exchange rate records.</response>/// <response code="200">The request succeeded and returned the i read only list&lt;cached exchange rate&gt; data.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<global::Voyara.Application.Abstractions.CachedExchangeRate>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetCachedExchangeRatesQuery(), cancellationToken));

    /// <summary>Clears the cache, or only the pairs containing one currency; returns the number removed.</summary>
    /// <param name="currency">Optional ISO 4217 code.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
/// <remarks>HTTP DELETE /api/v1/admin/exchange-rates/cache. Requires authentication and administrator authorization.</remarks>
///     /// <returns>The operation returns <c>200 OK</c> with the int representation on success.</returns><returns>The response is <c>200 OK</c> and contains a collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the int representation.</response><response code="200">The request succeeded and returned the int data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpDelete]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Clear([FromQuery] string? currency, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ClearExchangeRateCacheCommand(currency), cancellationToken));
}
