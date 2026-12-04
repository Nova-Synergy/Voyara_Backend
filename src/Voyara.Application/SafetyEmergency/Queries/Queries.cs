using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;
using Voyara.Domain.Enums;

namespace Voyara.Application.SafetyEmergency.Queries;

/// <summary>Gets one safety guide (public).</summary>
public sealed record GetSafetyGuideByIdQuery(Guid Id) : IQuery<SafetyGuideResponse>;

/// <summary>Lists safety guides ordered by title, optionally filtered by a title search (public). Pages start at 1.</summary>
public sealed record ListSafetyGuidesQuery(string? Search, int Page = 1, int PageSize = 20) : IQuery<PagedResult<SafetyGuideResponse>>;

/// <summary>Gets one embassy contact (admin).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetEmbassyContactByIdQuery(Guid Id) : IQuery<EmbassyContactResponse>;

/// <summary>Lists embassy contacts with optional filters (admin). Pages start at 1.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record ListEmbassyContactsQuery(
    string? HostCountryCode, string? NationalityCode, int Page = 1, int PageSize = 20)
    : IQuery<PagedResult<EmbassyContactResponse>>;

/// <summary>Gets one emergency contact (admin).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetEmergencyContactByIdQuery(Guid Id) : IQuery<EmergencyContactResponse>;

/// <summary>Lists emergency contacts with optional filters (admin). Pages start at 1.</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record ListEmergencyContactsQuery(
    EmergencyType? Type, ScopeType? ScopeType, string? ScopeId, int Page = 1, int PageSize = 20)
    : IQuery<PagedResult<EmergencyContactResponse>>;

/// <summary>
/// Gets the safety information of a published destination (F23-04): emergency numbers of the destination, its city and
/// its country, the embassies in its country (optionally only those of one nationality), and the safety guides.
/// </summary>
public sealed record GetDestinationSafetyQuery(Guid DestinationId, string? NationalityCode) : ICachedQuery<DestinationSafetyResponse>
{
    /// <inheritdoc />
    public string CacheKey =>
        $"safety-emergency:destination:{DestinationId}:{(NationalityCode ?? "all").Trim().ToUpperInvariant()}";

    /// <inheritdoc />
    public TimeSpan? Expiration => TimeSpan.FromMinutes(10);

    /// <inheritdoc />
    public IReadOnlyCollection<string> Tags => new[] { SafetyEmergencyErrors.CacheTag, "destinations" };
}
