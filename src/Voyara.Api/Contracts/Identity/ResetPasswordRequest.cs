namespace Voyara.Api.Contracts.Identity;

/// <summary>Request body for setting a new password with the token from the reset e-mail.</summary>
public sealed record ResetPasswordRequest(string Token, string NewPassword);
