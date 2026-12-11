using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Enums;

namespace Voyara.Application.CultureRules;

/// <summary>Where a destination sits in the geography, used to build its effective rules.</summary>
public sealed record DestinationScopeInfo(Guid DestinationId, Guid CityId, int CountryId, bool IsPublished);

/// <summary>Read port that checks and resolves the countries, cities and destinations a rule can target.</summary>
public interface IRuleScopeLookup
{
    /// <summary>Whether the country, city or destination of the scope exists.</summary>
    Task<bool> ExistsAsync(RuleScope scope, CancellationToken cancellationToken = default);

    /// <summary>Gets the city and country of a destination, or null when the destination does not exist.</summary>
    Task<DestinationScopeInfo?> GetDestinationAsync(Guid destinationId, CancellationToken cancellationToken = default);
}

/// <summary>Filter for the admin list of rules.</summary>
public sealed record LocalRuleFilter(
    IReadOnlyCollection<RuleType> Types,
    ScopeType? ScopeType,
    string? ScopeId,
    bool? IsOfficial,
    int Page,
    int PageSize);

/// <summary>Read port for listing rules with filters and paging (not tracked for changes).</summary>
public interface ILocalRuleReader
{
    /// <summary>Lists one page of rules and the total count.</summary>
    Task<(IReadOnlyList<LocalRule> Items, int TotalCount)> ListAsync(
        LocalRuleFilter filter,
        CancellationToken cancellationToken = default);
}
