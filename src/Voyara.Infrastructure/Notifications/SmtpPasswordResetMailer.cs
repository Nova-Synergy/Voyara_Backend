using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Voyara.Application.Abstractions.Identity;
using Voyara.Infrastructure.Identity;

namespace Voyara.Infrastructure.Notifications;

/// <summary>
/// Sends the password-reset e-mail through the SMTP server from the "Email" settings and builds the link to the
/// frontend's reset page. Sending runs in the background, so the HTTP response never waits for (or depends on)
/// the mail server; failures are logged with the host and port but never with credentials or the token.
/// </summary>
public sealed class SmtpPasswordResetMailer : IPasswordResetMailer
{
    private readonly EmailOptions _email;
    private readonly PasswordResetOptions _reset;
    private readonly ILogger<SmtpPasswordResetMailer> _logger;

    /// <summary>Creates the mailer.</summary>
    public SmtpPasswordResetMailer(
        IOptions<EmailOptions> email,
        IOptions<PasswordResetOptions> reset,
        ILogger<SmtpPasswordResetMailer> logger)
    {
        _email = email.Value;
        _reset = reset.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsConfigured
    {
        get
        {
            var configured =
                !string.IsNullOrWhiteSpace(_email.Host)
                && _email.Port > 0
                && IsValidAddress(_email.FromAddress)
                && ResolveFrontendBaseUrl() is not null;

            if (!configured)
            {
                _logger.LogError(
                    "Password reset e-mail is not configured. Set Email:Host, Email:FromAddress and " +
                    "PasswordReset:FrontendBaseUrl (or Cors:AllowedOrigins) for this environment.");
            }

            return configured;
        }
    }

    /// <inheritdoc />
    public void QueueResetLink(string toEmail, string fullName, string token)
    {
        var link = BuildLink(token);
        if (link is null)
        {
            _logger.LogError("Password reset link could not be built; no e-mail was queued.");
            return;
        }

        // Fire and forget on purpose: see the class summary. Everything the task needs is captured here.
        _ = Task.Run(() => SendAsync(toEmail, fullName, link));
    }

    /// <summary>Builds <c>{frontend}{ResetPath}?token={token}</c>; the token is URL-encoded.</summary>
    internal string? BuildLink(string token)
    {
        var baseUrl = ResolveFrontendBaseUrl();
        if (baseUrl is null)
        {
            return null;
        }

        var path = string.IsNullOrWhiteSpace(_reset.ResetPath) ? "/forgot-password" : _reset.ResetPath.Trim();
        if (!path.StartsWith('/'))
        {
            path = "/" + path;
        }

        return $"{baseUrl.TrimEnd('/')}{path}?token={Uri.EscapeDataString(token)}";
    }

    private async Task SendAsync(string toEmail, string fullName, string link)
    {
        try
        {
            var minutes = Math.Max(1, _reset.TokenLifetimeMinutes);
            var name = string.IsNullOrWhiteSpace(fullName) ? "there" : fullName.Trim();

            var text =
                $"Hi {name},\n\n" +
                "We received a request to reset the password of your Voyara account.\n" +
                $"Open this link to choose a new password (valid for {minutes} minutes, single use):\n\n" +
                $"{link}\n\n" +
                "If you did not ask for this, you can safely ignore this e-mail; your password stays the same.\n";

            var html =
                $"<p>Hi {WebUtility.HtmlEncode(name)},</p>" +
                "<p>We received a request to reset the password of your Voyara account.</p>" +
                $"<p><a href=\"{WebUtility.HtmlEncode(link)}\">Choose a new password</a><br/>" +
                $"The link is valid for {minutes} minutes and can be used once.</p>" +
                "<p>If you did not ask for this, you can safely ignore this e-mail; your password stays the same.</p>";

            using var message = new MailMessage
            {
                From = new MailAddress(_email.FromAddress, string.IsNullOrWhiteSpace(_email.FromName) ? null : _email.FromName),
                Subject = "Reset your Voyara password",
                Body = text,
                IsBodyHtml = false
            };
            message.To.Add(new MailAddress(toEmail));
            message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(html, null, MediaTypeNames.Text.Html));

            using var client = new SmtpClient(_email.Host, _email.Port)
            {
                EnableSsl = _email.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout = Math.Max(1, _email.TimeoutSeconds) * 1000
            };

            if (!string.IsNullOrWhiteSpace(_email.Username))
            {
                client.UseDefaultCredentials = false;
                client.Credentials = new NetworkCredential(_email.Username, _email.Password);
            }

            await client.SendMailAsync(message);

            _logger.LogInformation("Password reset e-mail handed to SMTP server {Host}:{Port}.", _email.Host, _email.Port);
        }
        catch (Exception exception)
        {
            // Never rethrow: this runs detached from the request. The log entry is how an operator finds out.
            _logger.LogError(
                exception,
                "Password reset e-mail could not be delivered through SMTP server {Host}:{Port} (TLS: {Tls}).",
                _email.Host,
                _email.Port,
                _email.EnableSsl);
        }
    }

    private string? ResolveFrontendBaseUrl()
    {
        // PasswordReset:FrontendBaseUrl, already defaulted to the first CORS origin when left empty.
        var candidate = _reset.FrontendBaseUrl;

        if (string.IsNullOrWhiteSpace(candidate)
            || !Uri.TryCreate(candidate.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return null;
        }

        return uri.GetLeftPart(UriPartial.Authority);
    }

    private static bool IsValidAddress(string? address)
        => !string.IsNullOrWhiteSpace(address) && MailAddress.TryCreate(address, out _);
}
