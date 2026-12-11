using System.ComponentModel.DataAnnotations;
using Voyara.Domain.Enums;

namespace Voyara.Api.Contracts.CultureRules;

/// <summary>
/// Request body for creating a rule. <c>ScopeId</c> is an int for countries and cities and a Guid for destinations.
/// </summary>
public sealed record CreateLocalRuleRequest(
    
    [Required]RuleType Type,
    
    [Required]ScopeType ScopeType,
    string ScopeId,
    
    [Required]bool IsOfficial,
    string? Source,
    string LanguageCode,
    string Title,
    string Content);

/// <summary>Request body for changing the type, the official flag and the source of a rule.</summary>
public sealed record UpdateLocalRuleRequest(
    [Required]RuleType Type,
    [Required] bool IsOfficial, string? Source);

/// <summary>Request body for setting the translation of one language.</summary>
public sealed record SetLocalRuleTranslationRequest(string Title, string Content);
