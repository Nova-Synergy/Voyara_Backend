using System.Text.Json;
using Voyara.Domain.Entities.Moderation;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Users;

/// <summary>Builds audit log entries for administrator actions on user accounts (FR-UMG-06).</summary>
internal static class UserAudit
{
    public const string TargetType = "User";

    public static Result<AuditLog> Create(Guid actorId, string action, Guid userId, object? details = null)
    {
        var json = details is null ? null : JsonSerializer.Serialize(details);
        return AuditLog.Create(actorId, action, TargetType, userId.ToString(), json);
    }
}
