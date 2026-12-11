using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Domain.Enums;

namespace Voyara.Application.CultureRules.Commands;

/// <summary>Creates a rule (culture, customs or local rule) with its first translation.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record CreateLocalRuleCommand(
    RuleKind Kind,
    RuleType Type,
    ScopeType ScopeType,
    string ScopeId,
    bool IsOfficial,
    string? Source,
    string LanguageCode,
    string Title,
    string Content) : ICommand<Guid>;

/// <summary>Changes the type, the official flag and the source of a rule. The scope never changes.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record UpdateLocalRuleCommand(
    RuleKind Kind,
    Guid Id,
    RuleType Type,
    bool IsOfficial,
    string? Source) : ICommand;

/// <summary>Adds the translation of a language, or replaces it when the language already has one.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record SetLocalRuleTranslationCommand(
    RuleKind Kind,
    Guid Id,
    string LanguageCode,
    string Title,
    string Content) : ICommand;

/// <summary>Removes the translation of a language. The last translation cannot be removed.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record RemoveLocalRuleTranslationCommand(RuleKind Kind, Guid Id, string LanguageCode) : ICommand;

/// <summary>Records that a rule was reviewed now.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record MarkLocalRuleReviewedCommand(RuleKind Kind, Guid Id) : ICommand;

/// <summary>Soft-deletes a rule.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record DeleteLocalRuleCommand(RuleKind Kind, Guid Id) : ICommand;
