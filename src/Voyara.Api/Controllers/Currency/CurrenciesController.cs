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
/// <remarks>HTTP GET /api/v1/currencies. No authentication is required.</remarks>
    /// <returns>The operation returns <c>200 OK</c> with a collection of currency records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of currency records.</response>/// <response code="200">The request succeeded and returned the i read only list&lt;currency response&gt; data.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<global::Voyara.Application.DTOs.CurrencyResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetSupportedCurrenciesQuery(), cancellationToken));

    /// <summary>Gets a supported currency.</summary>
    /// <param name="code">ISO 4217 code.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
/// <remarks>HTTP GET /api/v1/currencies/{code:alpha:length(3)}. No authentication is required.</remarks>
///     /// <returns>The operation returns <c>200 OK</c> with the currency representation on success.</returns><returns>The response is <c>200 OK</c> and contains a collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the currency representation.</response><response code="200">The request succeeded and returned the currency data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [AllowAnonymous]
    [HttpGet("{code:alpha:length(3)}")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.CurrencyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetByCode(string code, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetCurrencyByCodeQuery(code), cancellationToken));

    /// <summary>Gets the exchange rate between two currencies.</summary>
    /// <param name="from">Source currency.</param>
    /// <param name="to">Target currency.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
/// <remarks>HTTP GET /api/v1/currencies/rates. Requires authentication.</remarks>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with the exchange rate representation on success.</returns>urns>The response is <c>200 OK</c> and contains a collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned the exchange rate representation.</response>ponse code="200">The request succeeded and returned the exchange rate data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [Authorize]
    [HttpGet("rates")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.ExchangeRateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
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
/// <remarks>HTTP GET /api/v1/currencies/convert. Requires authentication.</remarks>
/// <returns    /// <returns>The operation returns <c>200 OK</c> with the currency conversion representation on success.</returns>>The response is <c>200 OK</c> and contains a collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <respons    /// <response code="200">The request succeeded and returned the currency conversion representation.</response>e code="200">The request succeeded and returned the currency conversion data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="401">Authentication is required to access this endpoint.</response>
/// <response code="403">The authenticated user does not satisfy the endpoint authorization policy.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [Authorize]
    [HttpGet("convert")]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.CurrencyConversionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Convert(
        [FromQuery] decimal amount,
        [FromQuery] string from,
        [FromQuery] string to,
        CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new ConvertCurrencyQuery(amount, from, to), cancellationToken));
}
