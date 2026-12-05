using Voyara.Domain.Entities.Moderation;
using Voyara.Domain.Enums;

namespace Voyara.Application.Moderation.DTOs;

/// <summary>
/// Represents the information returned when retrieving a moderation report.
/// </summary>
/// <param name="Id">The unique identifier of the report.</param>
/// <param name="ReporterId">The identifier of the user who submitted the report.</param>
/// <param name="TargetType">The type of object being reported.</param>
/// <param name="TargetId">The identifier of the reported object.</param>
/// <param name="Reason">The reason provided for the report.</param>
/// <param name="Comment">Optional additional information provided by the reporter.</param>
/// <param name="Status">The current moderation status of the report.</param>
/// <param name="ActionTaken">The moderation action taken, if any.</param>
/// <param name="ResolvedBy">The identifier of the admin who resolved the report, if resolved.</param>
/// <param name="IsResolved">Whether the report has reached its final state.</param>
/// <param name="CreatedAt">When the report was filed.</param>
/// <param name="UpdatedAt">When the report last changed (workflow step), if it ever did.</param>
/// <param name="AvailableActions">
/// The moderation actions an admin can take on the report right now: the actions that fit the reported
/// item, and only while the report is under investigation.
/// </param>
public sealed record ReportResponse(
    Guid Id,
    Guid ReporterId,
    ReportTargetType TargetType,
    Guid TargetId,
    string Reason,
    string? Comment,
    ReportStatus Status,
    ModerationAction? ActionTaken,
    Guid? ResolvedBy,
    bool IsResolved,
    DateTimeOffset? CreatedAt,
    DateTimeOffset? UpdatedAt,
    IReadOnlyList<ModerationAction> AvailableActions)
{
    /// <summary>Maps a report aggregate to its response.</summary>
    public static ReportResponse FromEntity(Report report)
    {
        var availableActions = report.Status == ReportStatus.Investigation
            ? Enum.GetValues<ModerationAction>().Where(report.Target.Allows).ToList()
            : new List<ModerationAction>();

        return new ReportResponse(
            report.Id,
            report.ReporterId,
            report.TargetType,
            report.TargetId,
            report.Reason,
            report.Comment,
            report.Status,
            report.ActionTaken,
            report.ResolvedBy,
            report.IsResolved,
            report.CreatedAt,
            report.UpdatedAt,
            availableActions);
    }
}
