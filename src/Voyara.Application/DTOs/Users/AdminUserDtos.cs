using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Voyara.Domain.Enums;

namespace Voyara.Application.DTOs.Users
{
    /// <summary>Admin user list entry (FR-UMG-01). Never carries authentication data.</summary>
    /// <param name="Nationality">Two-letter nationality code; null for users without a tourist profile.</param>
    public sealed record AdminUserListItemDto(
        Guid Id,
        string FullName,
        string Email,
        bool IsActive,
        bool EmailConfirmed,
        IReadOnlyList<string> Roles,
        DateTimeOffset? CreatedAt,
        string? Nationality);

    /// <summary>Admin view of a user's profile (FR-UMG-02). Never carries authentication data.</summary>
    /// <param name="Nationality">Two-letter nationality code; null for users without a tourist profile.</param>
    /// <param name="PreferredLanguage">Tourist profile language; null for users without a tourist profile.</param>
    /// <param name="Budget">Tourist profile budget level; null for users without a tourist profile.</param>
    /// <param name="PhotoUrl">Tourist profile photo; null when absent.</param>
    public sealed record AdminUserDetailsDto(
        Guid Id,
        string FullName,
        string Email,
        bool IsActive,
        bool EmailConfirmed,
        IReadOnlyList<string> Roles,
        DateTimeOffset? CreatedAt,
        string? Nationality,
        string? PreferredLanguage,
        BudgetLevel? Budget,
        string? PhotoUrl);

}
