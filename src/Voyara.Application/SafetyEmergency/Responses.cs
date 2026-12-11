using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Enums;

namespace Voyara.Application.SafetyEmergency;

/// <summary>A safety guide with its ordered steps.</summary>
public sealed record SafetyGuideResponse(Guid Id, string Title, IReadOnlyList<string> Steps)
{
    /// <summary>Maps a guide to its response.</summary>
    public static SafetyGuideResponse From(SafetyGuide guide) => new(guide.Id, guide.Title, guide.Steps.ToList());
}

/// <summary>An embassy or consulate.</summary>
public sealed record EmbassyContactResponse(
    Guid Id, string Name, string HostCountryCode, string RepresentedNationalityCode, string PhoneNumber, string? Address)
{
    /// <summary>Maps an embassy contact to its response.</summary>
    public static EmbassyContactResponse From(EmbassyContact e) =>
        new(e.Id, e.Name, e.HostCountryCode, e.RepresentedNationalityCode, e.PhoneNumber, e.Address);
}

/// <summary>An emergency number and the place it applies to.</summary>
public sealed record EmergencyContactResponse(
    Guid Id, EmergencyType Type, ScopeType ScopeType, string ScopeId, string Name, string PhoneNumber, string? Notes)
{
    /// <summary>Maps an emergency contact to its response.</summary>
    public static EmergencyContactResponse From(EmergencyContact c) =>
        new(c.Id, c.Type, c.Scope.Type, c.Scope.TargetId, c.Name, c.PhoneNumber, c.Notes);
}

/// <summary>
/// Everything a tourist needs for safety at a published destination: emergency numbers of the destination, its city
/// and its country (destination first), the embassies in its country, and the general safety guides.
/// </summary>
public sealed record DestinationSafetyResponse(
    Guid DestinationId,
    string CountryCode,
    IReadOnlyList<EmergencyContactResponse> EmergencyContacts,
    IReadOnlyList<EmbassyContactResponse> Embassies,
    IReadOnlyList<SafetyGuideResponse> SafetyGuides);
