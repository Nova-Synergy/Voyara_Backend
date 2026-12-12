using Voyara.Application.Abstractions;
using Voyara.Application.Identity.Commands.RefreshAccessToken;
using Voyara.Domain.Entities.Identity;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Identity;

public sealed class RefreshAccessTokenTests
{
    private readonly FakeClock _clock = new();
    private readonly FakeUserRepository _users = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeTokenService _tokens;
    private readonly RefreshAccessTokenCommandHandler _handler;
    private readonly User _user;

    public RefreshAccessTokenTests()
    {
        _tokens = new FakeTokenService(_clock);
        _handler = new RefreshAccessTokenCommandHandler(_users, _tokens, _clock, _unitOfWork);
        _user = IdentityTestData.CreateUserWithRefreshToken(_clock);
        _users.Users.Add(_user);
    }

    private static RefreshAccessTokenCommand Command(string token = IdentityTestData.SeedRefreshToken) => new(token);

    private RefreshToken Stored(string rawToken) => _user.RefreshTokens.Single(t => t.TokenHash == "rt:" + rawToken);

    [Fact]
    public async Task Refresh_ActiveToken_RotatesToANewPair()
    {
        var result = await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("refresh-1", result.Value.RefreshToken);
        Assert.NotEqual(IdentityTestData.SeedRefreshToken, result.Value.RefreshToken);
        Assert.NotNull(Stored(IdentityTestData.SeedRefreshToken).RevokedAt);
        Assert.NotNull(_user.FindActiveRefreshToken("rt:refresh-1", _clock.UtcNow));
        Assert.Equal(2, _user.RefreshTokens.Count);
        Assert.Equal(1, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Refresh_NewTokenCanBeRotatedAgain()
    {
        var first = await _handler.Handle(Command(), TestContext.Current.CancellationToken);
        var second = await _handler.Handle(Command(first.Value.RefreshToken), TestContext.Current.CancellationToken);

        Assert.True(second.IsSuccess);
        Assert.Equal(3, _user.RefreshTokens.Count);
        Assert.Single(_user.RefreshTokens, t => t.IsActive(_clock.UtcNow));
    }

    [Fact]
    public async Task Refresh_UnknownToken_ReturnsUnauthenticated()
    {
        var result = await _handler.Handle(Command("does-not-exist"), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthenticated, result.Error.Type);
        Assert.Equal("Auth.InvalidRefreshToken", result.Error.Code);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Refresh_ExpiredToken_IsRejectedWithoutRevokingOtherSessions()
    {
        // A second, still valid session of the same user.
        _user.IssueRefreshToken("rt:other-session", _clock.UtcNow.AddDays(30), _clock.UtcNow);
        _clock.UtcNow = _clock.UtcNow.AddDays(15); // the seed token (14 days) has expired

        var result = await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal("Auth.InvalidRefreshToken", result.Error.Code);
        Assert.Null(Stored("other-session").RevokedAt);
        Assert.Equal(2, _user.RefreshTokens.Count);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Refresh_ReusedRevokedToken_RevokesEveryActiveSessionAndPersistsIt()
    {
        var rotated = await _handler.Handle(Command(), TestContext.Current.CancellationToken);
        Assert.True(rotated.IsSuccess);

        // The old (already revoked) token shows up again: assume it was stolen.
        var replay = await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        Assert.True(replay.IsFailure);
        Assert.Equal(ErrorType.Unauthenticated, replay.Error.Type);
        Assert.Equal("Auth.InvalidRefreshToken", replay.Error.Code);
        Assert.All(_user.RefreshTokens, t => Assert.NotNull(t.RevokedAt));
        Assert.Null(_user.FindActiveRefreshToken("rt:" + rotated.Value.RefreshToken, _clock.UtcNow));
        Assert.Equal(2, _unitOfWork.SaveCalls); // rotation + reuse revocation were both persisted

        // The legitimate holder of the new token is logged out as well.
        var afterwards = await _handler.Handle(Command(rotated.Value.RefreshToken), TestContext.Current.CancellationToken);
        Assert.True(afterwards.IsFailure);
    }

    [Fact]
    public async Task Refresh_ReuseDetection_FailsClosedWhenPersistenceFails()
    {
        await _handler.Handle(Command(), TestContext.Current.CancellationToken);
        _unitOfWork.FailOnSave = _ => new InvalidOperationException("database unavailable");
        var tokensBefore = _user.RefreshTokens.Count;

        // The failure surfaces to the caller (HTTP 500); no new tokens are issued.
        await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.Handle(Command(), TestContext.Current.CancellationToken));

        Assert.Equal(tokensBefore, _user.RefreshTokens.Count);
    }

    [Fact]
    public async Task Refresh_ReuseDetection_ConcurrencyConflictStillReturnsInvalidToken()
    {
        await _handler.Handle(Command(), TestContext.Current.CancellationToken);
        _unitOfWork.FailOnSave = _ => new ConcurrencyConflictException();

        var result = await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal("Auth.InvalidRefreshToken", result.Error.Code);
    }

    [Fact]
    public async Task Refresh_PersistenceFailureWhileRotating_Propagates()
    {
        _unitOfWork.FailOnSave = _ => new InvalidOperationException("database unavailable");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.Handle(Command(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Refresh_TokenOfDeactivatedAccount_IsRejected()
    {
        _user.Deactivate(_clock.UtcNow);

        var result = await _handler.Handle(Command(), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthenticated, result.Error.Type);
        Assert.Null(_user.FindActiveRefreshToken("rt:" + IdentityTestData.SeedRefreshToken, _clock.UtcNow));
    }

    [Fact]
    public async Task Refresh_ConcurrentRequestsWithSameToken_OnlyOneRotationSucceeds()
    {
        // Each request loads its own copy of the user, both see an active token; the database concurrency
        // token lets the first save through and rejects the second.
        _users.LoadFactory = () => IdentityTestData.CreateUserWithRefreshToken(_clock);
        _unitOfWork.FailOnSave = call => call == 1 ? null : new ConcurrencyConflictException();

        var results = await Task.WhenAll(
            _handler.Handle(Command(), TestContext.Current.CancellationToken),
            _handler.Handle(Command(), TestContext.Current.CancellationToken));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        var loser = Assert.Single(results, r => r.IsFailure);
        Assert.Equal(ErrorType.Unauthenticated, loser.Error.Type);
        Assert.Equal("Auth.InvalidRefreshToken", loser.Error.Code);
    }

    [Fact]
    public void Validator_RequiresRefreshToken()
    {
        var validator = new RefreshAccessTokenCommandValidator();

        Assert.False(validator.Validate(new RefreshAccessTokenCommand("")).IsValid);
        Assert.True(validator.Validate(new RefreshAccessTokenCommand("token")).IsValid);
    }
}
