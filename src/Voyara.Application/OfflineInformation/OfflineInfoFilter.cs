using Voyara.Domain.Enums;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.OfflineInformation;

/// <summary>
/// What a caller wants to keep in offline content. Every field is optional; an empty filter keeps everything.
/// List values may also be comma-separated, for example <c>rules,transport</c>.
/// </summary>
/// <param name="Sections">Sections to include: rules, transport, safety, embassies, articles. Empty includes all.</param>
/// <param name="RuleTypes">Rule types to keep, for example DressCode. Empty keeps every type.</param>
/// <param name="OfficialRulesOnly">Keeps only rules marked as official.</param>
/// <param name="NationalityCode">Keeps only embassies that represent this nationality (two-letter code).</param>
/// <param name="HostCountryCode">Keeps only embassies in this country (two-letter code); packages default to the destinations' countries.</param>
/// <param name="ArticleTopic">Keeps only articles of this topic.</param>
public sealed record OfflineInfoFilter(
    IReadOnlyList<string>? Sections = null,
    IReadOnlyList<string>? RuleTypes = null,
    bool OfficialRulesOnly = false,
    string? NationalityCode = null,
    string? HostCountryCode = null,
    string? ArticleTopic = null)
{
    private const int MaxTopicLength = 100;

    /// <summary>Validates and normalizes the filter.</summary>
    public Result<ResolvedOfflineFilter> Resolve()
    {
        var sections = OfflineSections.None;
        var sectionValues = Split(Sections);
        foreach (var value in sectionValues)
        {
            var section = OfflineSectionNames.Parse(value);
            if (section is null)
                return Result.Failure<ResolvedOfflineFilter>(OfflineErrors.InvalidSection(value));

            sections |= section.Value;
        }

        if (sectionValues.Count == 0)
            sections = OfflineSections.All;

        HashSet<RuleType>? ruleTypes = null;
        var typeValues = Split(RuleTypes);
        if (typeValues.Count > 0)
        {
            ruleTypes = [];
            foreach (var value in typeValues)
            {
                var match = Enum.GetNames<RuleType>()
                    .FirstOrDefault(n => string.Equals(n, value, StringComparison.OrdinalIgnoreCase));
                if (match is null)
                    return Result.Failure<ResolvedOfflineFilter>(OfflineErrors.InvalidRuleType(value));

                ruleTypes.Add(Enum.Parse<RuleType>(match));
            }
        }

        var nationality = NormalizeCountry(NationalityCode, "Nationality");
        if (nationality.IsFailure)
            return Result.Failure<ResolvedOfflineFilter>(nationality.Error);

        var host = NormalizeCountry(HostCountryCode, "Host country");
        if (host.IsFailure)
            return Result.Failure<ResolvedOfflineFilter>(host.Error);

        var topic = string.IsNullOrWhiteSpace(ArticleTopic) ? null : ArticleTopic.Trim();
        if (topic is { Length: > MaxTopicLength })
            topic = topic[..MaxTopicLength];

        return new ResolvedOfflineFilter(
            sections, ruleTypes, OfficialRulesOnly, nationality.Value, host.Value, topic);
    }

    private static List<string> Split(IReadOnlyList<string>? values)
        => (values ?? [])
            .SelectMany(v => (v ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static Result<string?> NormalizeCountry(string? code, string name)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Result.Success<string?>(null);

        var normalized = code.Trim().ToUpperInvariant();
        return normalized.Length == 2 && normalized.All(char.IsAsciiLetterUpper)
            ? Result.Success<string?>(normalized)
            : Result.Failure<string?>(OfflineErrors.InvalidCountryCode(name));
    }
}

/// <summary>A validated <see cref="OfflineInfoFilter"/>.</summary>
/// <param name="Sections">The sections to include.</param>
/// <param name="RuleTypes">Rule types to keep; null keeps every type.</param>
/// <param name="OfficialRulesOnly">Keeps only official rules.</param>
/// <param name="NationalityCode">Represented nationality of embassies to keep, upper-case; null keeps all.</param>
/// <param name="HostCountryCode">Host country of embassies to keep, upper-case; null means "decided by the caller".</param>
/// <param name="ArticleTopic">Topic of articles to keep; null keeps all.</param>
public sealed record ResolvedOfflineFilter(
    OfflineSections Sections,
    IReadOnlySet<RuleType>? RuleTypes,
    bool OfficialRulesOnly,
    string? NationalityCode,
    string? HostCountryCode,
    string? ArticleTopic)
{
    /// <summary>Returns whether the section is included.</summary>
    /// <param name="section">The section to test.</param>
    public bool Includes(OfflineSections section) => (Sections & section) == section;
}

/// <summary>Names of the offline sections as used in requests and responses.</summary>
public static class OfflineSectionNames
{
    /// <summary>The accepted section names.</summary>
    public static IReadOnlyList<string> Tokens { get; } = ["rules", "transport", "safety", "embassies", "articles"];

    /// <summary>Parses a section name; returns null when it is unknown.</summary>
    /// <param name="value">The name, in any casing.</param>
    public static OfflineSections? Parse(string value) => value.Trim().ToLowerInvariant() switch
    {
        "rules" => OfflineSections.Rules,
        "transport" or "transportation" => OfflineSections.Transportation,
        "safety" => OfflineSections.SafetyGuides,
        "embassies" => OfflineSections.EmbassyContacts,
        "articles" => OfflineSections.AwarenessArticles,
        _ => null
    };

    /// <summary>Gets the names of the sections that are set.</summary>
    /// <param name="sections">The sections.</param>
    public static IReadOnlyList<string> ToNames(OfflineSections sections)
    {
        var names = new List<string>();
        if ((sections & OfflineSections.Rules) != 0) names.Add("rules");
        if ((sections & OfflineSections.Transportation) != 0) names.Add("transport");
        if ((sections & OfflineSections.SafetyGuides) != 0) names.Add("safety");
        if ((sections & OfflineSections.EmbassyContacts) != 0) names.Add("embassies");
        if ((sections & OfflineSections.AwarenessArticles) != 0) names.Add("articles");
        return names;
    }
}
