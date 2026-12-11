using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Enums;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.SafetyEmergency;

/// <summary>Application errors of the safety and emergency information feature.</summary>
public static class SafetyEmergencyErrors
{
    /// <summary>Cache tag shared by every cached safety and emergency query.</summary>
    public const string CacheTag = "safety-emergency";

    /// <summary>The safety guide does not exist.</summary>
    public static Error GuideNotFound(Guid id) => Error.NotFound("SafetyGuide.NotFound", $"Safety guide '{id}' was not found.");

    /// <summary>The embassy contact does not exist.</summary>
    public static Error EmbassyNotFound(Guid id) => Error.NotFound("EmbassyContact.NotFound", $"Embassy contact '{id}' was not found.");

    /// <summary>The emergency contact does not exist.</summary>
    public static Error ContactNotFound(Guid id) => Error.NotFound("EmergencyContact.NotFound", $"Emergency contact '{id}' was not found.");

    /// <summary>The scope identifier cannot be parsed for its scope type.</summary>
    public static readonly Error InvalidScopeId = Error.Validation(
        "EmergencyContact.InvalidScopeId", "The scope identifier is not valid for the scope type.");

    /// <summary>The country, city or destination of the scope does not exist.</summary>
    public static readonly Error ScopeTargetNotFound = Error.NotFound(
        "EmergencyContact.ScopeTargetNotFound", "The country, city or destination of the scope was not found.");

    /// <summary>The destination does not exist or is not published.</summary>
    public static Error DestinationNotFound(Guid id) => Error.NotFound("Destination.NotFound", $"Destination '{id}' was not found.");
}

/// <summary>Builds a <see cref="RuleScope"/> from a scope type and its identifier text (Guid for destinations and cities, int for countries).</summary>
public static class SafetyScopeParser
{
    /// <summary>Parses the identifier according to the scope type.</summary>
    public static Result<RuleScope> Parse(ScopeType type, string? id)
    {
        var text = id?.Trim() ?? string.Empty;
        switch (type)
        {
            case ScopeType.Destination when Guid.TryParse(text, out var guid):
                return RuleScope.ForDestination(guid);
            case ScopeType.City when Guid.TryParse(text, out var cityId):
                return RuleScope.ForCity(cityId);
            case ScopeType.Country when int.TryParse(text, out var countryId):
                return RuleScope.ForCountry(countryId);
            default:
                return Result.Failure<RuleScope>(SafetyEmergencyErrors.InvalidScopeId);
        }
    }
}
