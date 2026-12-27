using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Abstractions.Messaging;

namespace Voyara.Application.Identity.Commands.ChangeMyPassword;

/// <summary>Changes the password of the authenticated caller (any role) and ends every refresh-token session.</summary>
[AuthorizeRequest]
public sealed record ChangeMyPasswordCommand(string CurrentPassword, string NewPassword, string ConfirmNewPassword)
    : ICommand;
