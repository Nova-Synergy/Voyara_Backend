namespace Voyara.Infrastructure.Identity;

/// <summary>Password-reset settings bound from configuration (section "PasswordReset").</summary>
public sealed class PasswordResetOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "PasswordReset";

    /// <summary>
    /// Public address of the frontend, for example <c>https://app.example.com</c>. The reset link is built from
    /// it. When empty, the first entry of <c>Cors:AllowedOrigins</c> is used.
    /// </summary>
    public string FrontendBaseUrl { get; set; } = string.Empty;

    /// <summary>Frontend route that shows the "set a new password" form; it receives <c>?token=...</c>.</summary>
    public string ResetPath { get; set; } = "/forgot-password";

    /// <summary>How long a reset link stays valid, in minutes.</summary>
    public int TokenLifetimeMinutes { get; set; } = 15;
}
