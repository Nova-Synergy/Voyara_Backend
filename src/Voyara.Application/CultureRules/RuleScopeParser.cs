using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Enums;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.CultureRules;

/// <summary>Builds a <see cref="RuleScope"/> from the scope type and its identifier text.</summary>
/// <remarks>Destinations and cities are identified by Guid; countries by int.</remarks>
public static class RuleScopeParser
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
                return Result.Failure<RuleScope>(CultureRuleErrors.InvalidScopeId);
        }
    }
}
