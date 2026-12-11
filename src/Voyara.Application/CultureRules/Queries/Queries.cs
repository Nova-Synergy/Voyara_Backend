using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;
using Voyara.Domain.Enums;

namespace Voyara.Application.CultureRules.Queries;

/// <summary>Gets one rule of a kind with all its translations (admin).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetLocalRuleByIdQuery(RuleKind Kind, Guid Id) : IQuery<LocalRuleResponse>;

/// <summary>Lists the rules of a kind with optional filters (admin). Pages start at 1.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record ListLocalRulesQuery(
    RuleKind Kind,
    ScopeType? ScopeType,
    string? ScopeId,
    RuleType? Type,
    bool? IsOfficial,
    int Page = 1,
    int PageSize = 20) : IQuery<PagedResult<LocalRuleResponse>>;

/// <summary>
/// Gets the culture, customs and local rules that apply to a published destination: the rules of the
/// destination, of its city and of its country, with the text in the requested language.
/// </summary>
public sealed record GetDestinationCultureRulesQuery(
    Guid DestinationId,
    string? Language,
    RuleKind? Kind) : ICachedQuery<DestinationCultureRulesResponse>
{
    /// <inheritdoc />
    public string CacheKey =>
        $"culture-rules:destination:{DestinationId}:{(Language ?? "en").Trim().ToLowerInvariant()}:{Kind?.ToString() ?? "all"}";

    /// <inheritdoc />
    public TimeSpan? Expiration => TimeSpan.FromMinutes(10);

    /// <inheritdoc />
    public IReadOnlyCollection<string> Tags => new[] { "culture-rules", "destinations" };
}
