using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Application.Currency.Queries.ConvertCurrency;
using Voyara.Application.Currency.Queries.GetCurrencyByCode;
using Voyara.Application.Currency.Queries.GetExchangeRate;
using Voyara.Application.Currency.Queries.GetSupportedCurrencies;

namespace Voyara.Api.Controllers.Currency;

/// <summary>
/// Currency list (public), plus exchange rate and conversion endpoints for signed-in users; the live rate
/// service does not allow redistributing its data, so rates are not exposed anonymously.
/// </summary>
[Route("api/v1/currencies")]
public sealed class CurrenciesController : BaseApiController
{
    /// <summary>Lists the supported currencies.</summary>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    [AllowAnonymous]
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetSupportedCurrenciesQuery(), cancellationToken));

    /// <summary>Gets a supported currency.</summary>
    /// <param name="code">ISO 4217 code.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    [AllowAnonymous]
    [HttpGet("{code:alpha:length(3)}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetByCode(string code, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetCurrencyByCodeQuery(code), cancellationToken));

    /// <summary>Gets the exchange rate between two currencies.</summary>
    /// <param name="from">Source currency.</param>
    /// <param name="to">Target currency.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    [Authorize]
    [HttpGet("rates")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetRate(
        [FromQuery] string from,
        [FromQuery] string to,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetExchangeRateQuery(from, to), cancellationToken));

    /// <summary>Converts an amount between two currencies.</summary>
    /// <param name="amount">Amount in the source currency.</param>
    /// <param name="from">Source currency.</param>
    /// <param name="to">Target currency.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    [Authorize]
    [HttpGet("convert")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Convert(
        [FromQuery] decimal amount,
        [FromQuery] string from,
        [FromQuery] string to,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ConvertCurrencyQuery(amount, from, to), cancellationToken));
}
