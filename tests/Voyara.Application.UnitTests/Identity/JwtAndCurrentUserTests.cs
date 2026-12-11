
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Voyara.Infrastructure.Identity;
using Xunit;

namespace Voyara.Application.UnitTests.Identity;

public sealed class JwtAndCurrentUserTests
{
    private const string SigningKey = "unit-test-signing-key-with-more-than-32-bytes!";

    private static readonly string[] ExpectedRoles =
    [
        "Admin",
        "Tourist"
    ];

    private readonly FakeClock _clock = new();

    private JwtTokenService CreateService(string signingKey = SigningKey)
        => new(
            Options.Create(new JwtOptions
            {
                Issuer = "voyara-tests",
                Audience = "voyara-clients",
                SigningKey = signingKey,
                ExpirationMinutes = 30,
                RefreshTokenExpirationDays = 7
            }),
            _clock);

    private static TokenValidationParameters ValidationParameters(string signingKey = SigningKey) => new()
    {
        ValidIssuer = "voyara-tests",
        ValidAudience = "voyara-clients",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
        ValidateLifetime = false,
        NameClaimType = "sub",
        RoleClaimType = JwtTokenService.RoleClaimType
    };

    private static ClaimsPrincipal Validate(string token, string signingKey = SigningKey)
        => new JwtSecurityTokenHandler { MapInboundClaims = false }
            .ValidateToken(token, ValidationParameters(signingKey), out _);

    [Fact]
    public void AccessToken_CarriesIdentityEmailAndRoleClaims()
    {
        var user = IdentityTestData.CreateUser(roles: ["Tourist", "Admin"]);

        var accessToken = CreateService().CreateAccessToken(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken.Value);

        Assert.Equal(user.Id.ToString(), jwt.Claims.Single(c => c.Type == "sub").Value);
        Assert.Equal(IdentityTestData.Email, jwt.Claims.Single(c => c.Type == "email").Value);
        Assert.Equal(user.Id.ToString(), jwt.Claims.Single(c => c.Type == ClaimTypes.NameIdentifier).Value);

        Assert.Equal(
            ExpectedRoles,
            jwt.Claims
                .Where(c => c.Type == "role")
                .Select(c => c.Value)
                .OrderBy(v => v)
                .ToArray());

        Assert.False(string.IsNullOrWhiteSpace(jwt.Id));
        Assert.Equal("voyara-tests", jwt.Issuer);
        Assert.Contains("voyara-clients", jwt.Audiences);
    }

    [Fact]
    public void AccessToken_ExpiresAfterConfiguredLifetime()
    {
        var accessToken = CreateService().CreateAccessToken(IdentityTestData.CreateUser());

        Assert.Equal(_clock.UtcNow.AddMinutes(30), accessToken.ExpiresAt);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken.Value);

        Assert.Equal(
            _clock.UtcNow.AddMinutes(30).UtcDateTime,
            jwt.ValidTo,
            TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void AccessToken_IsAcceptedWithSigningKeyAndRejectedWithAnotherKey()
    {
        var token = CreateService().CreateAccessToken(IdentityTestData.CreateUser()).Value;

        Assert.NotNull(Validate(token));

        Assert.ThrowsAny<SecurityTokenException>(
            () => Validate(token, "another-signing-key-with-more-than-32-bytes"));
    }

    [Fact]
    public void AccessToken_WithTooShortSigningKey_Throws()
    {
        var service = CreateService("too-short");

        Assert.Throws<InvalidOperationException>(
            () => service.CreateAccessToken(IdentityTestData.CreateUser()));
    }

    [Fact]
    public void CurrentUser_ResolvesIdEmailAndRolesFromValidatedToken()
    {
        var user = IdentityTestData.CreateUser(roles: ["Tourist"]);

        var principal = Validate(CreateService().CreateAccessToken(user).Value);

        var currentUser = new CurrentUser(
            new HttpContextAccessor
            {
                HttpContext = new DefaultHttpContext
                {
                    User = principal
                }
            });

        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal(user.Id, currentUser.UserId);
        Assert.Equal(IdentityTestData.Email, currentUser.Email);
        Assert.True(currentUser.IsInRole("Tourist"));
        Assert.False(currentUser.IsInRole("Admin"));
    }

    [Fact]
    public void CurrentUser_WithoutHttpContext_IsAnonymous()
    {
        var currentUser = new CurrentUser(new HttpContextAccessor());

        Assert.False(currentUser.IsAuthenticated);
        Assert.Null(currentUser.UserId);
        Assert.Null(currentUser.Email);
        Assert.False(currentUser.IsInRole("Tourist"));
    }

    [Fact]
    public void RefreshToken_IsRandomAndOnlyItsHashIsDerivable()
    {
        var service = CreateService();

        var first = service.CreateRefreshToken();
        var second = service.CreateRefreshToken();

        Assert.NotEqual(first.Value, second.Value);
        Assert.NotEqual(first.Value, first.Hash);
        Assert.Equal(first.Hash, service.HashRefreshToken(first.Value));
        Assert.Equal(64, first.Hash.Length); // SHA-256 as hex
        Assert.True(first.Value.Length >= 80);
        Assert.Equal(_clock.UtcNow.AddDays(7), first.ExpiresAt);
    }
}
