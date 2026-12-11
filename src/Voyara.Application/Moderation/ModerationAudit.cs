using System.Text.Json;
using Voyara.Application.Administration.Users;
using Voyara.Application.Guides;
using Voyara.Domain.Entities.Moderation;
using Voyara.Domain.Enums;

namespace Voyara.Application.Moderation;

/// <summary>Shared helpers that build the moderation audit entries written by the report event handlers.</summary>
internal static class ModerationAudit
{
    /// <summary>Audit target type used for entries about the report itself.</summary>
    public const string ReportTarget = "Report";

    /// <summary>
    /// Audit target type of a moderated item. Users and guide profiles use the same names as the admin
    /// user and guide commands, so one item has a single history regardless of how it was changed.
    /// </summary>
    public static string TargetTypeName(ReportTargetType targetType) => targetType switch
    {
        ReportTargetType.User => UserAudit.TargetType,
        ReportTargetType.Guide => GuideAudit.TargetType,
        _ => targetType.ToString()
    };

    /// <summary>Creates an audit entry, or throws so the outbox retries the event when it is invalid.</summary>
    public static AuditLog Create(
        Guid actorId,
        string action,
        string targetType,
        Guid targetId,
        object details,
        DateTimeOffset occurredOn)
    {
        var result = AuditLog.Create(
            actorId, action, targetType, targetId.ToString(), JsonSerializer.Serialize(details), occurredOn);

        return result.IsSuccess
            ? result.Value
            : throw new InvalidOperationException($"Could not create the '{action}' audit entry: {result.Error}");
    }
}
