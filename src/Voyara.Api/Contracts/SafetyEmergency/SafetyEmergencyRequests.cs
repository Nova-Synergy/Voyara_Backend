using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Voyara.Domain.Enums;

namespace Voyara.Api.Contracts.SafetyEmergency;

/// <summary>Request body for creating or replacing a safety guide.</summary>
public sealed record SafetyGuideRequest(string Title, IReadOnlyList<string> Steps);

/// <summary>Request body for creating an embassy contact.</summary>
public sealed record CreateEmbassyContactRequest(
    string Name, string HostCountryCode, string RepresentedNationalityCode, string PhoneNumber, string? Address);

/// <summary>Request body for changing an embassy contact. The country codes never change.</summary>
public sealed record UpdateEmbassyContactRequest(string Name, string PhoneNumber, string? Address);

/// <summary>Request body for creating an emergency contact. <c>ScopeId</c> is an int for countries and cities and a Guid for destinations.</summary>
public sealed record CreateEmergencyContactRequest(

   [property: JsonRequired] EmergencyType Type,
   [property: JsonRequired]  ScopeType ScopeType, string ScopeId, string Name, string PhoneNumber, string? Notes);

/// <summary>Request body for changing an emergency contact. The scope never changes.</summary>
public sealed record UpdateEmergencyContactRequest(
    [property: JsonRequired] EmergencyType Type, string Name, string PhoneNumber, string? Notes);
