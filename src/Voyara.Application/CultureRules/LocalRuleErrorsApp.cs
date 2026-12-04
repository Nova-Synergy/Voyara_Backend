using Voyara.SharedKernel.Results;

namespace Voyara.Application.CultureRules;

/// <summary>Application errors of the culture, customs and local rules feature.</summary>
public static class CultureRuleErrors
{
    /// <summary>The rule does not exist (or belongs to another kind).</summary>
    public static Error NotFound(Guid id) => Error.NotFound("LocalRule.NotFound", $"Rule '{id}' was not found.");

    /// <summary>The rule type does not belong to the requested kind.</summary>
    public static readonly Error TypeNotInKind = Error.Validation(
        "LocalRule.TypeNotInKind", "The rule type does not belong to this kind of information.");

    /// <summary>The scope identifier cannot be parsed for its scope type.</summary>
    public static readonly Error InvalidScopeId = Error.Validation(
        "LocalRule.InvalidScopeId", "The scope identifier is not valid for the scope type.");

    /// <summary>The country, city or destination of the scope does not exist.</summary>
    public static readonly Error ScopeTargetNotFound = Error.NotFound(
        "LocalRule.ScopeTargetNotFound", "The country, city or destination of the scope was not found.");

    /// <summary>The destination does not exist or is not published.</summary>
    public static Error DestinationNotFound(Guid id) =>
        Error.NotFound("Destination.NotFound", $"Destination '{id}' was not found.");
}
