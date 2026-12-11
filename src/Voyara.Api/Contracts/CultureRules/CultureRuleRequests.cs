using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Voyara.Domain.Enums;

namespace Voyara.Api.Contracts.CultureRules;

/// <summary>
/// Request body for creating a rule. <c>ScopeId</c> is an int for countries and cities and a Guid for destinations.
/// </summary>
public sealed record CreateLocalRuleRequest(

    [property: JsonRequired] RuleType Type,

    [property: JsonRequired] ScopeType ScopeType,
    string ScopeId,

    [property: JsonRequired] bool IsOfficial,
    string? Source,
    string LanguageCode,
    string Title,
    string Content);

/// <summary>Request body for changing the type, the official flag and the source of a rule.</summary>
public sealed record UpdateLocalRuleRequest(
    [property: JsonRequired] RuleType Type,
    [property: JsonRequired] bool IsOfficial, string? Source);

/// <summary>Request body for setting the translation of one language.</summary>
public sealed record SetLocalRuleTranslationRequest(string Title, string Content);
