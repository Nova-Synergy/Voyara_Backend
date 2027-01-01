namespace Voyara.Application.Abstractions.Identity;

/// <summary>
/// Delivers the password-reset link by e-mail. The implementation owns the link format and the mail transport,
/// so the Application layer never sees URLs, SMTP settings or credentials.
/// </summary>
public interface IPasswordResetMailer
{
    /// <summary>Gets a value indicating whether e-mail delivery is configured on this server.</summary>
    bool IsConfigured { get; }

    /// <summary>
    /// Queues the reset e-mail and returns immediately, so the response time does not depend on the mail server
    /// (and cannot reveal whether the address belongs to an account). Delivery failures are logged, not thrown.
    /// </summary>
    /// <param name="toEmail">Recipient address.</param>
    /// <param name="fullName">Recipient display name.</param>
    /// <param name="token">The raw reset token to embed in the link.</param>
    void QueueResetLink(string toEmail, string fullName, string token);
}
