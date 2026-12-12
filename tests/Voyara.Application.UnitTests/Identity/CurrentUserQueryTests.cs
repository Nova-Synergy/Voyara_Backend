
using Voyara.Application.Identity.Queries.GetCurrentUser;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Identity;

public sealed class CurrentUserQueryTests
{
    private static readonly string[] ExpectedRoles =
    [
        "Admin",
        "Tourist"
    ];

    private readonly FakeClock _clock = new();
    private readonly FakeUserRepository _users = new();
    private readonly FakeCurrentUser _currentUser = new();
    private readonly GetCurrentUserQueryHandler _handler;

    public CurrentUserQueryTests() =>
        _handler = new GetCurrentUserQueryHandler(_currentUser, _users);

    [Fact]
    public async Task GetCurrentUser_Authenticated_ReturnsProfileWithRoles()
    {
        var user = IdentityTestData.CreateUser(roles: ["Tourist", "Admin"]);
        _users.Users.Add(user);
        _currentUser.UserId = user.Id;

        var result = await _handler.Handle(
            new GetCurrentUserQuery(),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(user.Id, result.Value.Id);
        Assert.Equal(IdentityTestData.Email, result.Value.Email);
        Assert.Equal(ExpectedRoles, result.Value.Roles);
        Assert.False(result.Value.EmailConfirmed);
    }

    [Fact]
    public async Task GetCurrentUser_Anonymous_ReturnsUnauthenticated()
    {
        var result = await _handler.Handle(
            new GetCurrentUserQuery(),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthenticated, result.Error.Type);
    }

    [Fact]
    public async Task GetCurrentUser_UserNoLongerExists_ReturnsNotFound()
    {
        _currentUser.UserId = Guid.NewGuid();

        var result = await _handler.Handle(
            new GetCurrentUserQuery(),
            TestContext.Current.CancellationToken);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task GetCurrentUser_DeactivatedAccount_ReturnsUnauthenticated()
    {
        var user = IdentityTestData.CreateUser();
        user.Deactivate(_clock.UtcNow);

        _users.Users.Add(user);
        _currentUser.UserId = user.Id;

        var result = await _handler.Handle(
            new GetCurrentUserQuery(),
            TestContext.Current.CancellationToken);

        Assert.Equal(ErrorType.Unauthenticated, result.Error.Type);
        Assert.Equal("Auth.AccountDeactivated", result.Error.Code);
    }
}
