namespace Voyara.Infrastructure.Notifications;

/// <summary>
/// SMTP settings bound from configuration (section "Email"). Supply the credentials per environment
/// (user-secrets or the <c>Email__Username</c> / <c>Email__Password</c> environment variables); never commit them.
/// </summary>
public sealed class EmailOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Email";

    /// <summary>SMTP server host name, for example <c>smtp.gmail.com</c>. Empty means e-mail is not configured.</summary>
    public string Host { get; set; } = string.Empty;

    /// <summary>SMTP port: 587 (STARTTLS) is the usual choice. Implicit-TLS port 465 is not supported by the built-in client.</summary>
    public int Port { get; set; } = 587;

    /// <summary>Whether to upgrade the connection with TLS (STARTTLS). Keep it on for every public provider.</summary>
    public bool EnableSsl { get; set; } = true;

    /// <summary>SMTP login; leave empty only for a relay that needs no authentication.</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>SMTP password or app password; supplied per environment, never hard-coded.</summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>Address shown in the "From" field; must be allowed by the SMTP provider.</summary>
    public string FromAddress { get; set; } = string.Empty;

    /// <summary>Display name shown next to <see cref="FromAddress"/>.</summary>
    public string FromName { get; set; } = "Voyara";

    /// <summary>Send timeout in seconds.</summary>
    public int TimeoutSeconds { get; set; } = 15;
}
