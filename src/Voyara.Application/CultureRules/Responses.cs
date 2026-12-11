using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Enums;

namespace Voyara.Application.CultureRules;

/// <summary>One translation of a rule.</summary>
public sealed record LocalRuleTranslationResponse(string LanguageCode, string Title, string Content);

/// <summary>A rule with all its translations (admin view).</summary>
public sealed record LocalRuleResponse(
    Guid Id,
    RuleKind Kind,
    RuleType Type,
    ScopeType ScopeType,
    string ScopeId,
    bool IsOfficial,
    string Source,
    DateTimeOffset LastReviewedAt,
    IReadOnlyList<LocalRuleTranslationResponse> Translations)
{
    /// <summary>Maps a rule to its admin response.</summary>
    public static LocalRuleResponse From(LocalRule rule) => new(
        rule.Id,
        RuleKinds.KindOf(rule.Type),
        rule.Type,
        rule.Scope.Type,
        rule.Scope.TargetId,
        rule.IsOfficial,
        rule.Source,
        rule.LastReviewedAt,
        rule.Translations
            .OrderBy(t => t.LanguageCode, StringComparer.OrdinalIgnoreCase)
            .Select(t => new LocalRuleTranslationResponse(t.LanguageCode, t.Title, t.Content))
            .ToList());
}

/// <summary>A rule that applies to a destination, with the text in one language.</summary>
public sealed record EffectiveRuleResponse(
    Guid Id,
    RuleType Type,
    ScopeType Level,
    bool IsOfficial,
    string Source,
    DateTimeOffset LastReviewedAt,
    string LanguageCode,
    string Title,
    string Content);

/// <summary>The culture, customs and local rules that apply to a destination (destination, city and country rules).</summary>
public sealed record DestinationCultureRulesResponse(
    Guid DestinationId,
    string Language,
    IReadOnlyList<EffectiveRuleResponse> Culture,
    IReadOnlyList<EffectiveRuleResponse> Customs,
    IReadOnlyList<EffectiveRuleResponse> LocalRules);
