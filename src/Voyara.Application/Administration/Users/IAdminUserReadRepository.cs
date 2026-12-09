using Voyara.Application.DTOs;
using Voyara.Application.DTOs.Users;

namespace Voyara.Application.Administration.Users;

/// <summary>Filters of the admin user list (FR-UMG-01).</summary>
/// <param name="Search">Partial, case-insensitive match on full name or e-mail.</param>
/// <param name="Role">Exact role name.</param>
/// <param name="IsActive">Account status.</param>
/// <param name="Nationality">Two-letter nationality code (users with a tourist profile only).</param>
/// <param name="CreatedFrom">Inclusive lower bound of the registration time.</param>
/// <param name="CreatedTo">Inclusive upper bound of the registration time.</param>
public sealed record AdminUserSearchCriteria(
    string? Search,
    string? Role,
    bool? IsActive,
    string? Nationality,
    DateTimeOffset? CreatedFrom,
    DateTimeOffset? CreatedTo);

/// <summary>Read side (CQRS) of admin user management; returns projections, never entities.</summary>
public interface IAdminUserReadRepository
{
    /// <summary>Returns one page of users matching the criteria.</summary>
    Task<PagedResult<AdminUserListItemDto>> SearchAsync(
        AdminUserSearchCriteria criteria, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Returns the details of one user, or null when the user does not exist.</summary>
    Task<AdminUserDetailsDto?> GetDetailsAsync(Guid userId, CancellationToken cancellationToken = default);
}
