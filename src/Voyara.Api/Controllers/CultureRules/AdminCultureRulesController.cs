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
    [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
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
    [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(string kind, Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new GetLocalRuleByIdQuery(Parse(kind), id), cancellationToken));

    /// <summary>Creates a rule with its first translation.</summary>
    [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(string kind, CreateLocalRuleRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new CreateLocalRuleCommand(
                Parse(kind), request.Type, request.ScopeType, request.ScopeId, request.IsOfficial,
                request.Source, request.LanguageCode, request.Title, request.Content),
            cancellationToken));

    /// <summary>Changes the type, the official flag and the source of a rule.</summary>
    [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(string kind, Guid id, UpdateLocalRuleRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new UpdateLocalRuleCommand(Parse(kind), id, request.Type, request.IsOfficial, request.Source), cancellationToken));

    /// <summary>Adds or replaces the translation of a language.</summary>
    [HttpPut("{id:guid}/translations/{languageCode}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> SetTranslation(
        string kind, Guid id, string languageCode, SetLocalRuleTranslationRequest request, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new SetLocalRuleTranslationCommand(Parse(kind), id, languageCode, request.Title, request.Content), cancellationToken));

    /// <summary>Removes the translation of a language.</summary>
    [HttpDelete("{id:guid}/translations/{languageCode}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RemoveTranslation(string kind, Guid id, string languageCode, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(
            new RemoveLocalRuleTranslationCommand(Parse(kind), id, languageCode), cancellationToken));

    /// <summary>Records that the rule was reviewed now.</summary>
    [HttpPost("{id:guid}/review")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> MarkReviewed(string kind, Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new MarkLocalRuleReviewedCommand(Parse(kind), id), cancellationToken));

    /// <summary>Deletes a rule (soft delete).</summary>
    [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(string kind, Guid id, CancellationToken cancellationToken)
        => HandleResult(await Sender.Send(new DeleteLocalRuleCommand(Parse(kind), id), cancellationToken));

    // The route constraint only lets the three known segments through.
    private static RuleKind Parse(string kind) =>
        RuleKinds.TryParseRoute(kind, out var parsed) ? parsed : throw new ArgumentOutOfRangeException(nameof(kind));
}
