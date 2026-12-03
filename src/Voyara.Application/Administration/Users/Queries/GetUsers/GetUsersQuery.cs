using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;
using Voyara.Application.DTOs.Users;

namespace Voyara.Application.Administration.Users.Queries.GetUsers;

/// <summary>Admin list of users with optional search and filters (FR-UMG-01).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetUsersQuery(
    string? Search = null,
    string? Role = null,
    bool? IsActive = null,
    string? Nationality = null,
    DateTimeOffset? CreatedFrom = null,
    DateTimeOffset? CreatedTo = null,
    int Page = 1,
    int PageSize = 10) : IQuery<PagedResult<AdminUserListItemDto>>;
