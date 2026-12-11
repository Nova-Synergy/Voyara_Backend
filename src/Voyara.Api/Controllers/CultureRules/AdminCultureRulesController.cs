using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Voyara.Api.Authorization;
using Voyara.Api.Contracts.CultureRules;
using Voyara.Application.CultureRules;
using Voyara.Application.CultureRules.Commands;
using Voyara.Application.CultureRules.Queries;
using Voyara.Domain.Enums;

namespace Voyara.Api.Controllers.CultureRules;

/// <summary>
/// Admin CRUD for culture information (<c>culture</c>), customs information (<c>customs</c>) and local rules
/// (<c>local-rules</c>). The three kinds share one controller because they are the same aggregate with different rule types.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[Route("api/v1/admin/{kind:regex(^(culture|customs|local-rules)$)}")]
public sealed class AdminCultureRulesController : BaseApiController
{
    /// <summary>Lists rules of the kind. Pages start at 1.</summary>
/// <remarks>HTTP GET . No controller or action authorization attribute is applied.</remarks>
/// <param name="kind">Rule collection key; accepted values are culture, customs, and local-rules.</param>
/// <param name="scopeType">Scope category used to identify the city, country, or destination.</param>
/// <param name="scopeId">Identifier of the city, country, or destination associated with the scope.</param>
/// <param name="type">Optional type used to filter or classify the requested record.</param>
/// <param name="isOfficial">Optional is official value used to filter or select the requested data.</param>
/// <param name="page">One-based page number to return.</param>
/// <param name="pageSize">Maximum number of items to include in a page.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
    /// <returns>The operation returns <c>200 OK</c> with a collection of local rule records on success.</returns>/// <returns>The response is <c>200 OK</c> and contains the operation result on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
    /// <response code="200">The request succeeded and returned a collection of local rule records.</response>/// <response code="200">The request succeeded and returned the paged result&lt;local rule response&gt; data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(global::Voyara.Application.DTOs.PagedResult<global::Voyara.Application.CultureRules.LocalRuleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> List(
        string kind,
        [FromQuery] ScopeType? scopeType,
        [FromQuery] string? scopeId,
        [FromQuery] RuleType? type,
        [FromQuery] bool? isOfficial,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => HandleResult(await Sender.Send(
            new ListLocalRulesQuery(Parse(kind), scopeType, scopeId, type, isOfficial, page, pageSize), cancellationToken));

    /// <summary>Gets one rule with all its translations.</summary>
/// <remarks>HTTP GET /{id:guid}. No controller or action authorization attribute is applied.</remarks>
/// <param name="kind">Rule collection key; accepted values are culture, customs, and local-rules.</param>
/// <param name="id">Identifier of the AdminCultureRulesController addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
///     /// <returns>The operation returns <c>200 OK</c> with the local rule representation on success.</returns><returns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
///     /// <response code="200">The request succeeded and returned the local rule representation.</response><response code="200">The request succeeded and returned the local rule data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(global::Voyara.Application.CultureRules.LocalRuleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(string kind, Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetLocalRuleByIdQuery(Parse(kind), id), cancellationToken));

    /// <summary>Creates a rule with its first translation.</summary>
/// <remarks>HTTP POST . No controller or action authorization attribute is applied.</remarks>
/// <param name="kind">Rule collection key; accepted values are culture, customs, and local-rules.</param>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <ret    /// <returns>The operation returns <c>200 OK</c> with the resource identifier on success.</returns>urns>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <res    /// <response code="200">The request succeeded and returned the resource identifier.</response>ponse code="200">The request succeeded and returned the guid data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(string kind, CreateLocalRuleRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new CreateLocalRuleCommand(
                Parse(kind), request.Type, request.ScopeType, request.ScopeId, request.IsOfficial,
                request.Source, request.LanguageCode, request.Title, request.Content),
            cancellationToken));

    /// <summary>Changes the type, the official flag and the source of a rule.</summary>
/// <remarks>HTTP PUT /{id:guid}. No controller or action authorization attribute is applied.</remarks>
/// <param name="kind">Rule collection key; accepted values are culture, customs, and local-rules.</param>
/// <param name="id">Identifier of the AdminCultureRulesController addressed by this operation.</param>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>>The response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <respons    /// <response code="200">The request succeeded and returned the new resource identifier.</response>e code="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(string kind, Guid id, UpdateLocalRuleRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new UpdateLocalRuleCommand(Parse(kind), id, request.Type, request.IsOfficial, request.Source), cancellationToken));

    /// <summary>Adds or replaces the translation of a language.</summary>
/// <remarks>HTTP PUT /{id:guid}/translations/{languageCode}. No controller or action authorization attribute is applied.</remarks>
/// <param name="kind">Rule collection key; accepted values are culture, customs, and local-rules.</param>
/// <param name="id">Identifier of the translation addressed by this operation.</param>
/// <param name="languageCode">Language code identifying the translation.</param>
/// <param name="request">Validated body containing the values required for this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns>The    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns> response is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response co    /// <response code="200">The request succeeded and returned the new resource identifier.</response>de="200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPut("{id:guid}/translations/{languageCode}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> SetTranslation(
        string kind, Guid id, string languageCode, SetLocalRuleTranslationRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new SetLocalRuleTranslationCommand(Parse(kind), id, languageCode, request.Title, request.Content), cancellationToken));

    /// <summary>Removes the translation of a language.</summary>
/// <remarks>HTTP DELETE /{id:guid}/translations/{languageCode}. No controller or action authorization attribute is applied.</remarks>
/// <param name="kind">Rule collection key; accepted values are culture, customs, and local-rules.</param>
/// <param name="id">Identifier of the translation addressed by this operation.</param>
/// <param name="languageCode">Language code identifying the translation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns>The res    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>ponse is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="    /// <response code="200">The request succeeded and returned the new resource identifier.</response>200">The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpDelete("{id:guid}/translations/{languageCode}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RemoveTranslation(string kind, Guid id, string languageCode, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new RemoveLocalRuleTranslationCommand(Parse(kind), id, languageCode), cancellationToken));

    /// <summary>Records that the rule was reviewed now.</summary>
/// <remarks>HTTP POST /{id:guid}/review. No controller or action authorization attribute is applied.</remarks>
/// <param name="kind">Rule collection key; accepted values are culture, customs, and local-rules.</param>
/// <param name="id">Identifier of the review addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns>The respons    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns>e is <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200"    /// <response code="200">The request succeeded and returned the new resource identifier.</response>>The request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpPost("{id:guid}/review")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> MarkReviewed(string kind, Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new MarkLocalRuleReviewedCommand(Parse(kind), id), cancellationToken));

    /// <summary>Deletes a rule (soft delete).</summary>
/// <remarks>HTTP DELETE /{id:guid}. No controller or action authorization attribute is applied.</remarks>
/// <param name="kind">Rule collection key; accepted values are culture, customs, and local-rules.</param>
/// <param name="id">Identifier of the AdminCultureRulesController addressed by this operation.</param>
/// <param name="cancellationToken">Token that cancels the request if the client disconnects.</param>
/// <returns>The response is    /// <returns>The operation returns <c>200 OK</c> with the new resource identifier on success.</returns> <c>200 OK</c> and contains a paged collection of results on success; mapped failures return <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/>.</returns>
/// <response code="200">The    /// <response code="200">The request succeeded and returned the new resource identifier.</response> request succeeded and returned the data data.</response>
/// <response code="400">The request body or query values are invalid or fail application validation.</response>
/// <response code="404">The requested resource could not be found.</response>
/// <response code="409">The operation conflicts with the current resource state or a unique value.</response>
/// <response code="500">An unexpected server error occurred.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(global::Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(string kind, Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new DeleteLocalRuleCommand(Parse(kind), id), cancellationToken));

    // The route constraint only lets the three known segments through.
    private static RuleKind Parse(string kind) =>
        RuleKinds.TryParseRoute(kind, out var parsed) ? parsed : throw new ArgumentOutOfRangeException(nameof(kind));
}
