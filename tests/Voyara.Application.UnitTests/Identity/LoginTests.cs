using Voyara.Application.Identity.Commands.Login;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Identity;

public sealed class LoginTests
{
    private readonly FakeClock _clock = new();
    private readonly FakeUserRepository _users = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly LoginCommandHandler _handler;

    public LoginTests()
    {
        _handler = new LoginCommandHandler(
            _users, new FakePasswordHasher(), new FakeTokenService(_clock), _clock, _unitOfWork);
    }

    [Fact]
    public async Task Login_ValidCredentials_IssuesTokensAndStoresRefreshTokenHash()
    {
        var user = IdentityTestData.CreateUser(roles: ["Tourist"]);
        _users.Users.Add(user);

        var result = await _handler.Handle(new LoginCommand(IdentityTestData.Email, IdentityTestData.Password), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("Bearer", result.Value.TokenType);
        Assert.Equal($"access-{IdentityTestData.Email}", result.Value.AccessToken);
        Assert.Equal("refresh-1", result.Value.RefreshToken);

        var stored = Assert.Single(user.RefreshTokens);
        Assert.Equal("rt:refresh-1", stored.TokenHash);
        Assert.NotEqual(result.Value.RefreshToken, stored.TokenHash);
        Assert.Equal(1, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Login_EmailIsCaseInsensitive()
    {
        _users.Users.Add(IdentityTestData.CreateUser());

        var result = await _handler.Handle(new LoginCommand("  Tourist@EXAMPLE.com ", IdentityTestData.Password), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthenticatedWithoutTokens()
    {
        var user = IdentityTestData.CreateUser();
        _users.Users.Add(user);

        var result = await _handler.Handle(new LoginCommand(IdentityTestData.Email, "Wr0ng!Password"), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthenticated, result.Error.Type);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
        Assert.Empty(user.RefreshTokens);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsSameErrorAsWrongPassword()
    {
        var result = await _handler.Handle(new LoginCommand("nobody@example.com", IdentityTestData.Password), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthenticated, result.Error.Type);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Login_InactiveAccount_IsRejectedEvenWithCorrectPassword()
    {
        var user = IdentityTestData.CreateUser();
        user.Deactivate(_clock.UtcNow);
        _users.Users.Add(user);

        var result = await _handler.Handle(new LoginCommand(IdentityTestData.Email, IdentityTestData.Password), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthenticated, result.Error.Type);
        Assert.Equal("Auth.AccountDeactivated", result.Error.Code);
        Assert.Empty(user.RefreshTokens);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Login_InactiveAccountWithWrongPassword_DoesNotRevealAccountState()
    {
        var user = IdentityTestData.CreateUser();
        user.Deactivate(_clock.UtcNow);
        _users.Users.Add(user);

        var result = await _handler.Handle(new LoginCommand(IdentityTestData.Email, "Wr0ng!Password"), TestContext.Current.CancellationToken);

        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    [Fact]
    public async Task Login_OutdatedPasswordHash_IsUpgradedAfterSuccessfulVerification()
    {
        var user = IdentityTestData.CreateUser(passwordHash: "old:" + IdentityTestData.Password);
        _users.Users.Add(user);

        var result = await _handler.Handle(new LoginCommand(IdentityTestData.Email, IdentityTestData.Password), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var update = Assert.Single(_users.PasswordHashUpdates);
        Assert.Same(user, update.User);
        Assert.Equal("hash:" + IdentityTestData.Password, update.PasswordHash);
        Assert.Equal(1, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Login_CurrentPasswordHash_IsNotRewritten()
    {
        _users.Users.Add(IdentityTestData.CreateUser());

        await _handler.Handle(new LoginCommand(IdentityTestData.Email, IdentityTestData.Password), TestContext.Current.CancellationToken);

        Assert.Empty(_users.PasswordHashUpdates);
    }

    [Fact]
    public async Task Login_OutdatedHashWithWrongPassword_IsNotRewritten()
    {
        _users.Users.Add(IdentityTestData.CreateUser(passwordHash: "old:" + IdentityTestData.Password));

        var result = await _handler.Handle(new LoginCommand(IdentityTestData.Email, "Wr0ng!Password"), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Empty(_users.PasswordHashUpdates);
    }

    [Fact]
    public async Task Login_OutdatedHashOfInactiveAccount_IsNotRewritten()
    {
        var user = IdentityTestData.CreateUser(passwordHash: "old:" + IdentityTestData.Password);
        user.Deactivate(_clock.UtcNow);
        _users.Users.Add(user);

        await _handler.Handle(new LoginCommand(IdentityTestData.Email, IdentityTestData.Password), TestContext.Current.CancellationToken);

        Assert.Empty(_users.PasswordHashUpdates);
    }

    [Fact]
    public async Task Login_PersistenceFailure_PropagatesInsteadOfReturningTokens()
    {
        _users.Users.Add(IdentityTestData.CreateUser());
        _unitOfWork.FailOnSave = _ => new InvalidOperationException("database unavailable");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _handler.Handle(new LoginCommand(IdentityTestData.Email, IdentityTestData.Password), TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Validator_RequiresEmailAndPassword()
    {
        var validator = new LoginCommandValidator();

        Assert.False(validator.Validate(new LoginCommand("", IdentityTestData.Password)).IsValid);
        Assert.False(validator.Validate(new LoginCommand(IdentityTestData.Email, "")).IsValid);
        Assert.True(validator.Validate(new LoginCommand(IdentityTestData.Email, IdentityTestData.Password)).IsValid);
    }
}
