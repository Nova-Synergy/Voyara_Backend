using Microsoft.Extensions.Options;
using Voyara.Application.Abstractions.Identity;
using Voyara.Application.Identity.Commands.ForgotPassword;
using Voyara.Application.Identity.Commands.ResetPassword;
using Voyara.Domain.Entities.Identity;
using Voyara.Infrastructure.Identity;
using Voyara.SharedKernel.Results;
using Xunit;

namespace Voyara.Application.UnitTests.Identity;

/// <summary>Records the reset e-mails instead of sending them.</summary>
internal sealed class FakePasswordResetMailer : IPasswordResetMailer
{
    public bool IsConfigured { get; set; } = true;

    public List<(string Email, string FullName, string Token)> Sent { get; } = [];

    public void QueueResetLink(string toEmail, string fullName, string token) => Sent.Add((toEmail, fullName, token));
}

public sealed class PasswordResetTests
{
    private const string SigningKey = "unit-test-signing-key-with-more-than-32-bytes!";
    private const string NewPassword = "NewPassw0rd!";

    private readonly FakeClock _clock = new();
    private readonly FakeUserRepository _users = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakePasswordResetMailer _mailer = new();
    private readonly PasswordResetTokenService _tokens;
    private readonly User _user;

    public PasswordResetTests()
    {
        _tokens = new PasswordResetTokenService(
            Options.Create(new JwtOptions { SigningKey = SigningKey }),
            Options.Create(new PasswordResetOptions { TokenLifetimeMinutes = 15 }),
            _clock);

        _user = IdentityTestData.CreateUserWithRefreshToken(_clock);
        _users.Users.Add(_user);
    }

    private ForgotPasswordCommandHandler ForgotHandler() => new(_users, _tokens, _mailer);

    private ResetPasswordCommandHandler ResetHandler() => new(_users, _tokens, new FakePasswordHasher(), _clock, _unitOfWork);

    private async Task<string> RequestTokenAsync()
    {
        var result = await ForgotHandler().Handle(
            new ForgotPasswordCommand(IdentityTestData.Email), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        return Assert.Single(_mailer.Sent).Token;
    }

    [Fact]
    public async Task Forgot_ActiveAccount_QueuesOneEmailWithAValidToken()
    {
        var token = await RequestTokenAsync();

        Assert.Equal(IdentityTestData.Email, _mailer.Sent[0].Email);
        Assert.Equal(_user.Id, _tokens.TryGetUserId(token));
        Assert.True(_tokens.IsValidFor(token, _user));
    }

    [Fact]
    public async Task Forgot_UnknownEmail_SucceedsLikeAKnownOneButSendsNothing()
    {
        var result = await ForgotHandler().Handle(
            new ForgotPasswordCommand("nobody@example.com"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Empty(_mailer.Sent);
    }

    [Fact]
    public async Task Forgot_DeactivatedAccount_SucceedsButSendsNothing()
    {
        _user.Deactivate(_clock.UtcNow);

        var result = await ForgotHandler().Handle(
            new ForgotPasswordCommand(IdentityTestData.Email), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Empty(_mailer.Sent);
    }

    [Fact]
    public async Task Forgot_EmailNotConfigured_FailsWithAClearErrorForEveryAddress()
    {
        _mailer.IsConfigured = false;

        var known = await ForgotHandler().Handle(
            new ForgotPasswordCommand(IdentityTestData.Email), TestContext.Current.CancellationToken);
        var unknown = await ForgotHandler().Handle(
            new ForgotPasswordCommand("nobody@example.com"), TestContext.Current.CancellationToken);

        Assert.True(known.IsFailure);
        Assert.True(unknown.IsFailure);
        Assert.Equal(known.Error.Code, unknown.Error.Code);
        Assert.Empty(_mailer.Sent);
    }

    [Fact]
    public async Task Reset_ValidToken_ChangesPasswordAndEndsAllSessions()
    {
        var token = await RequestTokenAsync();

        var result = await ResetHandler().Handle(
            new ResetPasswordCommand(token, NewPassword), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal("hash:" + NewPassword, _user.PasswordHash);
        Assert.NotNull(_user.RefreshTokens.Single().RevokedAt);
        Assert.Equal(1, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Reset_SameTokenTwice_SecondUseIsRejected()
    {
        var token = await RequestTokenAsync();
        var first = await ResetHandler().Handle(
            new ResetPasswordCommand(token, NewPassword), TestContext.Current.CancellationToken);

        var second = await ResetHandler().Handle(
            new ResetPasswordCommand(token, "Another1Passw0rd!"), TestContext.Current.CancellationToken);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsFailure);
        Assert.Equal(ErrorType.Validation, second.Error.Type);
        Assert.Equal("hash:" + NewPassword, _user.PasswordHash);
    }

    [Fact]
    public async Task Reset_TokenIsRejectedOnceThePasswordChangedBySomeOtherWay()
    {
        var token = await RequestTokenAsync();
        _user.ChangePassword("hash:Changed1Elsewhere!", _clock.UtcNow);

        var result = await ResetHandler().Handle(
            new ResetPasswordCommand(token, NewPassword), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal("hash:Changed1Elsewhere!", _user.PasswordHash);
    }

    [Fact]
    public async Task Reset_ExpiredToken_IsRejected()
    {
        var token = await RequestTokenAsync();
        _clock.UtcNow = _clock.UtcNow.AddMinutes(16);

        var result = await ResetHandler().Handle(
            new ResetPasswordCommand(token, NewPassword), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal("Auth.InvalidResetToken", result.Error.Code);
        Assert.Equal(IdentityTestData.Password, _user.PasswordHash["hash:".Length..]);
    }

    [Fact]
    public async Task Reset_TamperedToken_IsRejected()
    {
        var token = await RequestTokenAsync();
        var tampered = token[..^1] + (token[^1] == 'A' ? 'B' : 'A');

        var result = await ResetHandler().Handle(
            new ResetPasswordCommand(tampered, NewPassword), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Theory]
    [InlineData("not-a-token")]
    [InlineData("AAAA")]
    [InlineData("%%%%")]
    public async Task Reset_GarbageToken_IsRejected(string token)
    {
        var result = await ResetHandler().Handle(
            new ResetPasswordCommand(token, NewPassword), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal("Auth.InvalidResetToken", result.Error.Code);
    }

    [Fact]
    public async Task Reset_TokenSignedWithAnotherKey_IsRejected()
    {
        var token = await RequestTokenAsync();
        var otherServer = new PasswordResetTokenService(
            Options.Create(new JwtOptions { SigningKey = "a-completely-different-signing-key-0123456789" }),
            Options.Create(new PasswordResetOptions()),
            _clock);

        Assert.Null(otherServer.TryGetUserId(token));
    }

    [Fact]
    public void ResetValidator_RejectsMissingTokenAndWeakPasswords()
    {
        var validator = new ResetPasswordCommandValidator();

        Assert.False(validator.Validate(new ResetPasswordCommand("", NewPassword)).IsValid);
        Assert.False(validator.Validate(new ResetPasswordCommand("token", "")).IsValid);
        Assert.False(validator.Validate(new ResetPasswordCommand("token", "weak")).IsValid);
        Assert.False(validator.Validate(new ResetPasswordCommand("token", "NoSpecial1Char")).IsValid);
        Assert.True(validator.Validate(new ResetPasswordCommand("token", NewPassword)).IsValid);
    }

    [Fact]
    public void ForgotValidator_RejectsMissingAndMalformedEmail()
    {
        var validator = new ForgotPasswordCommandValidator();

        Assert.False(validator.Validate(new ForgotPasswordCommand("")).IsValid);
        Assert.False(validator.Validate(new ForgotPasswordCommand("not-an-email")).IsValid);
        Assert.True(validator.Validate(new ForgotPasswordCommand("user@example.com")).IsValid);
    }
}
