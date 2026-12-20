namespace Voyara.Api.Contracts.Identity;

/// <summary>Request body for asking for a password-reset e-mail.</summary>
public sealed record ForgotPasswordRequest(string Email);
