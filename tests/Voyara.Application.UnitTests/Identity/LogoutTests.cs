using Voyara.Application.Abstractions;
using Voyara.Application.Identity.Commands.Logout;
using Voyara.Domain.Entities.Identity;
using Xunit;

namespace Voyara.Application.UnitTests.Identity;

public sealed class LogoutTests
{
    private readonly FakeClock _clock = new();
    private readonly FakeUserRepository _users = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly LogoutCommandHandler _handler;
    private readonly User _user;

    public LogoutTests()
    {
        _handler = new LogoutCommandHandler(_users, new FakeTokenService(_clock), _clock, _unitOfWork);
        _user = IdentityTestData.CreateUserWithRefreshToken(_clock);
        _users.Users.Add(_user);
    }

    private static LogoutCommand Command(string token = IdentityTestData.SeedRefreshToken) => new(token);

    private RefreshToken Token => _user.RefreshTokens.Single();

    [Fact]
    public async Task Logout_ActiveToken_RevokesItAndPersists()
    {
        var result = await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.NotNull(Token.RevokedAt);
        Assert.Null(_user.FindActiveRefreshToken("rt:" + IdentityTestData.SeedRefreshToken, _clock.UtcNow));
        Assert.Equal(1, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Logout_AlreadyRevokedToken_SucceedsAndKeepsOriginalRevocationTime()
    {
        await _handler.Handle(Command(), TestContext.Current.CancellationToken);
        var revokedAt = Token.RevokedAt;
        _clock.UtcNow = _clock.UtcNow.AddHours(1);

        var result = await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(revokedAt, Token.RevokedAt);
    }

    [Fact]
    public async Task Logout_ExpiredToken_Succeeds()
    {
        _clock.UtcNow = _clock.UtcNow.AddDays(30);

        var result = await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Logout_UnknownToken_SucceedsWithoutSaving()
    {
        var result = await _handler.Handle(Command("does-not-exist"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, _unitOfWork.SaveCalls);
        Assert.Null(Token.RevokedAt);
    }

    [Fact]
    public async Task Logout_ConcurrencyConflict_StillSucceeds()
    {
        _unitOfWork.FailOnSave = _ => new ConcurrencyConflictException();

        var result = await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Logout_OnlyEndsTheGivenSession()
    {
        _user.IssueRefreshToken("rt:other-session", _clock.UtcNow.AddDays(14), _clock.UtcNow);

        await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        Assert.NotNull(_user.RefreshTokens.Single(t => t.TokenHash == "rt:" + IdentityTestData.SeedRefreshToken).RevokedAt);
        Assert.Null(_user.RefreshTokens.Single(t => t.TokenHash == "rt:other-session").RevokedAt);
    }
}
