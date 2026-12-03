namespace Voyara.Api.Contracts.Users
{
    /// <summary>Body of the admin assign-role endpoint.</summary>
    public sealed record AssignUserRoleRequest(string RoleName);
}
