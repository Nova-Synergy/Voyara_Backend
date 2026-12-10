using Voyara.Domain.Enums;

namespace Voyara.Application.CultureRules;

/// <summary>
/// The three kinds of information of feature F22. All of them are stored as <c>LocalRule</c> aggregates;
/// the kind is derived from <see cref="RuleType"/>, so the completed Domain model is not changed.
/// </summary>
public enum RuleKind
{
    /// <summary>Culture information: religious practice and social behavior.</summary>
    Culture,

    /// <summary>Customs information: dress code and other customs.</summary>
    Customs,

    /// <summary>Local rules: laws, restricted areas, photography and safety rules.</summary>
    LocalRules
}

/// <summary>Maps <see cref="RuleKind"/> to the <see cref="RuleType"/> values it contains.</summary>
public static class RuleKinds
{
    private static readonly RuleType[] CultureTypes = [RuleType.Religious, RuleType.Behavior];
    private static readonly RuleType[] CustomsTypes = [RuleType.DressCode, RuleType.Custom];
    private static readonly RuleType[] LocalRuleTypes =
        [RuleType.LocalLaw, RuleType.RestrictedArea, RuleType.Photography, RuleType.Safety];

    /// <summary>The rule types that belong to the kind.</summary>
    public static IReadOnlyCollection<RuleType> TypesOf(RuleKind kind) => kind switch
    {
        RuleKind.Culture => CultureTypes,
        RuleKind.Customs => CustomsTypes,
        _ => LocalRuleTypes
    };

    /// <summary>The kind that contains the rule type.</summary>
    public static RuleKind KindOf(RuleType type) =>
        CultureTypes.Contains(type) ? RuleKind.Culture
        : CustomsTypes.Contains(type) ? RuleKind.Customs
        : RuleKind.LocalRules;

    /// <summary>Whether the rule type belongs to the kind.</summary>
    public static bool Contains(RuleKind kind, RuleType type) => KindOf(type) == kind;

    /// <summary>Parses the route segment used by the API: <c>culture</c>, <c>customs</c> or <c>local-rules</c>.</summary>
    public static bool TryParseRoute(string? segment, out RuleKind kind)
    {
        switch (segment?.Trim().ToLowerInvariant())
        {
            case "culture": kind = RuleKind.Culture; return true;
            case "customs": kind = RuleKind.Customs; return true;
            case "local-rules": kind = RuleKind.LocalRules; return true;
            default: kind = default; return false;
        }
    }
}
