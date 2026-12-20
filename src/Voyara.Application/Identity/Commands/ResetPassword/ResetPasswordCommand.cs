using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Identity.Commands.ResetPassword;

/// <summary>
/// Sets a new password using the token from the reset e-mail. Holding a valid token is the proof of ownership,
/// so no access token is required. Every refresh token of the account is revoked on success.
/// </summary>
public sealed record ResetPasswordCommand(string Token, string NewPassword) : ICommand;
