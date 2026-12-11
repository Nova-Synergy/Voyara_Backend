using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Enums;

namespace Voyara.Application.SafetyEmergency;

/// <summary>Where a destination sits in the geography, used to build its safety information.</summary>
public sealed record SafetyDestinationInfo(Guid DestinationId, Guid CityId, int CountryId, string CountryCode, bool IsPublished);

/// <summary>Read port that checks and resolves the countries, cities and destinations an emergency contact can target.</summary>
public interface ISafetyScopeLookup
{
    /// <summary>Whether the country, city or destination of the scope exists.</summary>
    Task<bool> ExistsAsync(RuleScope scope, CancellationToken cancellationToken = default);

    /// <summary>Gets the city, the country and the country code of a destination, or null when it does not exist.</summary>
    Task<SafetyDestinationInfo?> GetDestinationAsync(Guid destinationId, CancellationToken cancellationToken = default);
}

/// <summary>Persistence port for safety guides.</summary>
public interface ISafetyGuideRepository
{
    /// <summary>Gets a safety guide (tracked), or null.</summary>
    Task<SafetyGuide?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Lists one page of guides ordered by title, with the total count (not tracked). Pages start at 1.</summary>
    Task<(IReadOnlyList<SafetyGuide> Items, int TotalCount)> ListAsync(
        string? search, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Lists every guide ordered by title (not tracked).</summary>
    Task<IReadOnlyList<SafetyGuide>> ListAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Registers a new guide for insertion.</summary>
    void Add(SafetyGuide guide);
}

/// <summary>Persistence port for embassy contacts.</summary>
public interface IEmbassyContactRepository
{
    /// <summary>Gets an embassy contact (tracked), or null.</summary>
    Task<EmbassyContact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Lists one page of embassy contacts with optional filters (not tracked). Pages start at 1.</summary>
    Task<(IReadOnlyList<EmbassyContact> Items, int TotalCount)> ListAsync(
        string? hostCountryCode, string? nationalityCode, int page, int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Lists the embassies located in a country, optionally only those of one nationality (not tracked).</summary>
    Task<IReadOnlyList<EmbassyContact>> ListByHostCountryAsync(
        string hostCountryCode, string? nationalityCode, CancellationToken cancellationToken = default);

    /// <summary>Registers a new embassy contact for insertion.</summary>
    void Add(EmbassyContact contact);
}

/// <summary>Persistence port for emergency contacts.</summary>
public interface IEmergencyContactRepository
{
    /// <summary>Gets an emergency contact (tracked), or null.</summary>
    Task<EmergencyContact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Lists one page of emergency contacts with optional filters (not tracked). Pages start at 1.</summary>
    Task<(IReadOnlyList<EmergencyContact> Items, int TotalCount)> ListAsync(
        EmergencyType? type, ScopeType? scopeType, string? scopeId, int page, int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Lists the contacts of any of the given scopes (not tracked).</summary>
    Task<IReadOnlyList<EmergencyContact>> ListByScopesAsync(
        IReadOnlyCollection<RuleScope> scopes, CancellationToken cancellationToken = default);

    /// <summary>Registers a new contact for insertion.</summary>
    void Add(EmergencyContact contact);
}
