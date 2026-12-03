using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Users;

/// <summary>Application-level errors of the admin user management module.</summary>
public static class UserErrors
{
    public static readonly Error NotAuthenticated =
        Error.Unauthorized("Users.NotAuthenticated", "Authentication is required.");

    public static readonly Error NotFound =
        Error.NotFound("Users.NotFound", "The user was not found.");

    public static readonly Error RoleNotFound =
        Error.NotFound("Users.RoleNotFound", "The requested role does not exist.");

    public static readonly Error CannotDeactivateSelf =
        Error.Conflict("Users.CannotDeactivateSelf", "An administrator cannot deactivate their own account.");

    public static readonly Error LastAdmin =
        Error.Conflict("Users.LastAdmin", "The last remaining Admin cannot be deactivated or lose the Admin role.");

    public static readonly Error AdminRoleRequiresAdmin =
        Error.Unauthorized("Users.AdminRoleRequiresAdmin", "Only an Admin can grant the Admin role.");
}
