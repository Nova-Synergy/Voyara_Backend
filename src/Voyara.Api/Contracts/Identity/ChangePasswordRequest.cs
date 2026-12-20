namespace Voyara.Api.Contracts.Identity;

/// <summary>Request body for changing the password of the signed-in account.</summary>
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword, string ConfirmNewPassword);
