using Voyara.Domain.Enums;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Moderation;

/// <summary>What is known about an existing report target.</summary>
/// <param name="OwnerId">The user who owns the item (author of a review, owner of a guide profile), when it has one.</param>
public sealed record ReportTargetInfo(Guid? OwnerId);

/// <summary>
/// Port to the items that can be reported (reviews, users, guides, destinations, content).
/// Lets the reporting use cases confirm that a target exists and apply a moderation action to it
/// without depending on every module's persistence.
/// </summary>
public interface IReportTargetGateway
{
    /// <summary>Finds the target, or returns <c>null</c> when it does not exist.</summary>
    Task<ReportTargetInfo?> FindAsync(
        ReportTargetType targetType,
        Guid targetId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies a moderation action to the target. The change is tracked and saved by the caller's unit of work.
    /// Fails when the target does not exist or its current state does not allow the action.
    /// </summary>
    Task<Result> ApplyActionAsync(
        ReportTargetType targetType,
        Guid targetId,
        ModerationAction action,
        Guid adminId,
        CancellationToken cancellationToken = default);
}
