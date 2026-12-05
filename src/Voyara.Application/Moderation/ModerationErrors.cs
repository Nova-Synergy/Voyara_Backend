using Voyara.Domain.Enums;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Moderation;

/// <summary>Application-level errors of the reporting and moderation feature (F29).</summary>
public static class ModerationErrors
{
    /// <summary>The reported item does not exist (or was already removed).</summary>
    public static Error TargetNotFound(ReportTargetType targetType, Guid targetId) =>
        Error.NotFound("Report.TargetNotFound", $"The reported {targetType} '{targetId}' was not found.");

    /// <summary>The reporter owns the item they are trying to report.</summary>
    public static readonly Error CannotReportOwnContent =
        Error.Validation("Report.CannotReportOwnContent", "You cannot report your own content.");

    /// <summary>The moderation action could not be applied to the target in its current state.</summary>
    public static Error ActionNotAllowed(ModerationAction action, string reason) =>
        Error.Conflict("Moderation.ActionNotAllowed", $"The action {action} could not be applied: {reason}");
}
