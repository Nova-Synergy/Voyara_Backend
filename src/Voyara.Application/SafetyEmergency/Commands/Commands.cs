using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Domain.Enums;

namespace Voyara.Application.SafetyEmergency.Commands;

/// <summary>Creates a safety guide (F23-01).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record CreateSafetyGuideCommand(string Title, IReadOnlyList<string> Steps) : ICommand<Guid>;

/// <summary>Replaces the title and the steps of a safety guide.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record UpdateSafetyGuideCommand(Guid Id, string Title, IReadOnlyList<string> Steps) : ICommand;

/// <summary>Soft-deletes a safety guide.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record DeleteSafetyGuideCommand(Guid Id) : ICommand;

/// <summary>Creates an embassy contact (F23-02).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record CreateEmbassyContactCommand(
    string Name, string HostCountryCode, string RepresentedNationalityCode, string PhoneNumber, string? Address) : ICommand<Guid>;

/// <summary>Changes the name, phone number and address of an embassy contact. The two country codes never change.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record UpdateEmbassyContactCommand(Guid Id, string Name, string PhoneNumber, string? Address) : ICommand;

/// <summary>Soft-deletes an embassy contact.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record DeleteEmbassyContactCommand(Guid Id) : ICommand;

/// <summary>Creates an emergency contact for a country, a city or a destination (F23-03).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record CreateEmergencyContactCommand(
    EmergencyType Type, ScopeType ScopeType, string ScopeId, string Name, string PhoneNumber, string? Notes) : ICommand<Guid>;

/// <summary>Changes the type, name, phone number and notes of an emergency contact. The scope never changes.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record UpdateEmergencyContactCommand(
    Guid Id, EmergencyType Type, string Name, string PhoneNumber, string? Notes) : ICommand;

/// <summary>Soft-deletes an emergency contact.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record DeleteEmergencyContactCommand(Guid Id) : ICommand;
