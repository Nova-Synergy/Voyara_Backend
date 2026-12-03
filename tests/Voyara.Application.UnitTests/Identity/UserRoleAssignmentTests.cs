using Voyara.Application.Abstractions.Authorization;
using Voyara.Domain.Entities.Identity;
using Xunit;

namespace Voyara.Application.UnitTests.Identity;

public sealed class UserRoleAssignmentTests
{
    [Fact]
    public void AssignRole_GrantsRoleOnceAndIgnoresCase()
    {
        var user = IdentityTestData.CreateUser();

        user.AssignRole(Role.Create(Roles.Tourist));
        user.AssignRole(Role.Create("tourist"));

        Assert.Single(user.Roles);
        Assert.True(user.HasRole("TOURIST"));
        Assert.False(user.HasRole(Roles.Admin));
    }

    [Fact]
    public void RemoveRole_WithdrawsOnlyThatRole()
    {
        var user = IdentityTestData.CreateUser(roles: [Roles.Tourist, Roles.Admin]);

        user.RemoveRole(Role.Create(Roles.Admin));

        Assert.True(user.HasRole(Roles.Tourist));
        Assert.False(user.HasRole(Roles.Admin));
    }
}
