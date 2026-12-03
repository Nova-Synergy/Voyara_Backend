using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Voyara.Application.Abstractions.Identity;
using Voyara.Domain.Entities.Identity;
using Voyara.Infrastructure.Identity;
using Xunit;

namespace Voyara.Application.UnitTests.Identity;

public sealed class PasswordHasherTests
{
    private readonly IdentityPasswordHasher _hasher = new();

    [Fact]
    public void Hash_IsSaltedAndNeverContainsThePassword()
    {
        var first = _hasher.Hash(IdentityTestData.Password);
        var second = _hasher.Hash(IdentityTestData.Password);

        Assert.NotEqual(first, second);
        Assert.DoesNotContain(IdentityTestData.Password, first);
        Assert.True(first.Length <= 500); // fits the PasswordHash column
    }

    [Fact]
    public void Verify_CorrectPassword_Succeeds()
    {
        var hash = _hasher.Hash(IdentityTestData.Password);

        Assert.Equal(PasswordVerificationOutcome.Success, _hasher.Verify(IdentityTestData.Password, hash));
    }

    [Fact]
    public void Verify_WrongPassword_Fails()
    {
        var hash = _hasher.Hash(IdentityTestData.Password);

        Assert.Equal(PasswordVerificationOutcome.Failed, _hasher.Verify("Wr0ng!Password", hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-valid-hash")]
    public void Verify_MissingOrMalformedHash_FailsWithoutThrowing(string hash)
    {
        Assert.Equal(PasswordVerificationOutcome.Failed, _hasher.Verify(IdentityTestData.Password, hash));
    }

    [Fact]
    public void Verify_HashInOutdatedFormat_SucceedsAndAsksForRehash()
    {
        var legacy = new PasswordHasher<User>(Options.Create(new PasswordHasherOptions
        {
            CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV2
        }));
        var oldHash = legacy.HashPassword(null!, IdentityTestData.Password);

        Assert.Equal(PasswordVerificationOutcome.SuccessRehashNeeded, _hasher.Verify(IdentityTestData.Password, oldHash));
        Assert.Equal(PasswordVerificationOutcome.Failed, _hasher.Verify("Wr0ng!Password", oldHash));

        // The upgraded hash verifies cleanly and no longer needs a rehash.
        var upgraded = _hasher.Hash(IdentityTestData.Password);
        Assert.Equal(PasswordVerificationOutcome.Success, _hasher.Verify(IdentityTestData.Password, upgraded));
    }
}
