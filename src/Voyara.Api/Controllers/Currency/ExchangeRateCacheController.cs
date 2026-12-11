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
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetCachedExchangeRatesQuery(), cancellationToken));

    /// <summary>Clears the cache, or only the pairs containing one currency; returns the number removed.</summary>
    /// <param name="currency">Optional ISO 4217 code.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    [HttpDelete]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Clear([FromQuery] string? currency, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ClearExchangeRateCacheCommand(currency), cancellationToken));
}
