using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs.Users;

namespace Voyara.Application.Administration.Users.Queries.GetUserDetails;

/// <summary>Admin view of one user's profile (FR-UMG-02).</summary>
[AuthorizeRequest(Roles.Admin)]
public sealed record GetUserDetailsQuery(Guid UserId) : IQuery<AdminUserDetailsDto>;
