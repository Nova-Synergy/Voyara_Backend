using Voyara.Domain.Entities.Identity;

namespace Voyara.Application.Administration.Users;

/// <summary>
/// Write side of admin user management. It loads tracked aggregates on the scoped unit of work and never
/// saves: the handler's single SaveChanges commits the change and its audit entry together.
/// </summary>
public interface IAdminUserStore
{
    /// <summary>Loads a tracked user together with its roles and refresh tokens, or null when not found.</summary>
    Task<User?> GetUserForUpdateAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Finds an existing role by name, or null when no such role exists.</summary>
    Task<Role?> FindRoleByNameAsync(string roleName, CancellationToken cancellationToken = default);

    /// <summary>Returns whether an active user other than <paramref name="excludedUserId"/> holds the role.</summary>
    Task<bool> AnyOtherActiveUserInRoleAsync(
        string roleName, Guid excludedUserId, CancellationToken cancellationToken = default);
}
