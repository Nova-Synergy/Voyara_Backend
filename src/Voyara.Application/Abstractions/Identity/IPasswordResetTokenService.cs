using Voyara.Domain.Entities.Identity;

namespace Voyara.Application.Abstractions.Identity;

/// <summary>
/// Creates and verifies password-reset tokens. A token is signed, expires after a short time and stops being
/// valid as soon as the user's password changes, so it can be used only once.
/// </summary>
public interface IPasswordResetTokenService
{
    /// <summary>Creates a reset token bound to the user and to the user's current password.</summary>
    string Create(User user);

    /// <summary>
    /// Checks the structure, signature and expiry of a token and returns the id of the user it was issued to,
    /// or <see langword="null"/> when the token is malformed, tampered with or expired.
    /// </summary>
    Guid? TryGetUserId(string token);

    /// <summary>
    /// Returns whether the token is valid for the user right now: genuine, not expired, issued to this user and
    /// issued against the password the user still has (a token is dead once the password changed).
    /// </summary>
    bool IsValidFor(string token, User user);
}
