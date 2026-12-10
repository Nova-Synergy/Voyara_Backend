namespace Voyara.Application.Abstractions.Identity;

/// <summary>Outcome of checking a password against a stored hash.</summary>
public enum PasswordVerificationOutcome
{
    /// <summary>The password does not match.</summary>
    Failed = 0,

    /// <summary>The password matches.</summary>
    Success = 1,

    /// <summary>The password matches but the stored hash uses outdated parameters and should be replaced.</summary>
    SuccessRehashNeeded = 2
}

/// <summary>One-way password hashing; the raw password is never stored.</summary>
public interface IPasswordHasher
{
    /// <summary>Returns a salted hash of the password.</summary>
    string Hash(string password);

    /// <summary>Checks a password against a stored hash in constant time.</summary>
    PasswordVerificationOutcome Verify(string password, string passwordHash);
}
