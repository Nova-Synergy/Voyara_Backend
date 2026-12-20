using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Identity.Commands.ForgotPassword;

/// <summary>
/// Starts a password reset: e-mails a single-use reset link when an active account uses the address.
/// Always succeeds for a well-formed address so the answer never reveals whether an account exists.
/// </summary>
public sealed record ForgotPasswordCommand(string Email) : ICommand;
