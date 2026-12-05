using Microsoft.EntityFrameworkCore;
using Voyara.Application.Abstractions;
using Voyara.Application.Abstractions.Authorization;
using Voyara.Application.Administration.Users;
using Voyara.Application.Moderation;
using Voyara.Domain.Entities.Catalog;
using Voyara.Domain.Entities.Community;
using Voyara.Domain.Entities.Guides;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Enums;
using Voyara.SharedKernel.Results;

namespace Voyara.Infrastructure.Persistence.Repositories.Moderation;

/// <summary>
/// Finds reported items and applies moderation actions to them, using each item's own domain behaviour.
/// Changes are only tracked; the calling command saves them in its unit of work.
/// </summary>
/// <remarks>
/// How an action maps to each kind of item:
/// <list type="bullet">
/// <item><description><b>Review</b>: Hide hides it from public view; Delete soft-deletes it.</description></item>
/// <item><description><b>Destination</b>: Hide archives it (removed from the public catalog); Delete archives it and soft-deletes it.</description></item>
/// <item><description><b>Content</b> (awareness article): same as a destination.</description></item>
/// <item><description><b>User</b>: Warn changes nothing (the warning is the audit entry); Suspend deactivates the account and revokes its sessions.</description></item>
/// <item><description><b>Guide</b>: Warn changes nothing; Suspend suspends the guide profile.</description></item>
/// </list>
/// </remarks>
public sealed class ReportTargetGateway : IReportTargetGateway
{
    private readonly VoyaraDbContext _context;
    private readonly IAdminUserStore _users;
    private readonly IDateTime _dateTime;

    /// <summary>Creates the gateway.</summary>
    public ReportTargetGateway(VoyaraDbContext context, IAdminUserStore users, IDateTime dateTime)
    {
        _context = context;
        _users = users;
        _dateTime = dateTime;
    }

    /// <inheritdoc />
    public async Task<ReportTargetInfo?> FindAsync(
        ReportTargetType targetType,
        Guid targetId,
        CancellationToken cancellationToken = default)
    {
        switch (targetType)
        {
            case ReportTargetType.Review:
                var review = await _context.Set<Review>()
                    .AsNoTracking()
                    .Where(r => r.Id == targetId)
                    .Select(r => new { r.UserId })
                    .FirstOrDefaultAsync(cancellationToken);
                return review is null ? null : new ReportTargetInfo(review.UserId);

            case ReportTargetType.Guide:
                var guide = await _context.Set<GuideProfile>()
                    .AsNoTracking()
                    .Where(p => p.Id == targetId && !p.IsDeleted)
                    .Select(p => new { p.UserId })
                    .FirstOrDefaultAsync(cancellationToken);
                return guide is null ? null : new ReportTargetInfo(guide.UserId);

            case ReportTargetType.User:
                return await _context.Users.AnyAsync(u => u.Id == targetId, cancellationToken)
                    ? new ReportTargetInfo(targetId)
                    : null;

            case ReportTargetType.Destination:
                return await _context.Destinations.AnyAsync(d => d.Id == targetId, cancellationToken)
                    ? new ReportTargetInfo(null)
                    : null;

            case ReportTargetType.Content:
                return await _context.Set<AwarenessArticle>().AnyAsync(a => a.Id == targetId, cancellationToken)
                    ? new ReportTargetInfo(null)
                    : null;

            default:
                return null;
        }
    }

    /// <inheritdoc />
    public async Task<Result> ApplyActionAsync(
        ReportTargetType targetType,
        Guid targetId,
        ModerationAction action,
        Guid adminId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return targetType switch
            {
                ReportTargetType.Review => await ApplyToReviewAsync(targetId, action, adminId, cancellationToken),
                ReportTargetType.Destination => await ApplyToDestinationAsync(targetId, action, cancellationToken),
                ReportTargetType.Content => await ApplyToContentAsync(targetId, action, cancellationToken),
                ReportTargetType.User => await ApplyToUserAsync(targetId, action, adminId, cancellationToken),
                ReportTargetType.Guide => await ApplyToGuideAsync(targetId, action, cancellationToken),
                _ => Result.Failure(ModerationErrors.ActionNotAllowed(action, $"unsupported target {targetType}."))
            };
        }
        catch (InvalidOperationException exception)
        {
            // Entity methods that guard their own state throw; report it as a conflict, not a server error.
            return Result.Failure(ModerationErrors.ActionNotAllowed(action, exception.Message));
        }
    }

    private async Task<Result> ApplyToReviewAsync(
        Guid id, ModerationAction action, Guid adminId, CancellationToken cancellationToken)
    {
        var review = await _context.Set<Review>().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (review is null)
        {
            return Result.Failure(ModerationErrors.TargetNotFound(ReportTargetType.Review, id));
        }

        return action switch
        {
            ModerationAction.Hide => review.Hide(adminId, review.Rating),

            // The review aggregate only lets its author delete it, so the removal is done on the author's
            // behalf. The audit trail still records the admin who took the action.
            ModerationAction.Delete => review.Delete(review.UserId),

            _ => Result.Failure(ModerationErrors.ActionNotAllowed(action, "it does not apply to a review."))
        };
    }

    private async Task<Result> ApplyToDestinationAsync(
        Guid id, ModerationAction action, CancellationToken cancellationToken)
    {
        var destination = await _context.Destinations.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (destination is null)
        {
            return Result.Failure(ModerationErrors.TargetNotFound(ReportTargetType.Destination, id));
        }

        switch (action)
        {
            case ModerationAction.Hide:
                destination.Archive();
                return Result.Success();

            case ModerationAction.Delete:
                if (destination.Status != DestinationStatus.Archived)
                {
                    destination.Archive();
                }

                destination.IsDeleted = true;
                return Result.Success();

            default:
                return Result.Failure(ModerationErrors.ActionNotAllowed(action, "it does not apply to a destination."));
        }
    }

    private async Task<Result> ApplyToContentAsync(
        Guid id, ModerationAction action, CancellationToken cancellationToken)
    {
        var article = await _context.Set<AwarenessArticle>().FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (article is null)
        {
            return Result.Failure(ModerationErrors.TargetNotFound(ReportTargetType.Content, id));
        }

        switch (action)
        {
            case ModerationAction.Hide:
                article.Archive();
                return Result.Success();

            case ModerationAction.Delete:
                article.Archive();
                article.IsDeleted = true;
                return Result.Success();

            default:
                return Result.Failure(ModerationErrors.ActionNotAllowed(action, "it does not apply to content."));
        }
    }

    private async Task<Result> ApplyToUserAsync(
        Guid id, ModerationAction action, Guid adminId, CancellationToken cancellationToken)
    {
        var user = await _users.GetUserForUpdateAsync(id, cancellationToken);
        if (user is null)
        {
            return Result.Failure(ModerationErrors.TargetNotFound(ReportTargetType.User, id));
        }

        switch (action)
        {
            case ModerationAction.Warn:
                // A warning does not change the account; it is recorded in the audit log.
                return Result.Success();

            case ModerationAction.Suspend:
                if (user.Id == adminId)
                {
                    return Result.Failure(UserErrors.CannotDeactivateSelf);
                }

                if (!user.IsActive)
                {
                    return Result.Failure(ModerationErrors.ActionNotAllowed(action, "the account is already deactivated."));
                }

                if (user.HasRole(Roles.Admin)
                    && !await _users.AnyOtherActiveUserInRoleAsync(Roles.Admin, user.Id, cancellationToken))
                {
                    return Result.Failure(UserErrors.LastAdmin);
                }

                user.Deactivate(_dateTime.UtcNow);
                return Result.Success();

            default:
                return Result.Failure(ModerationErrors.ActionNotAllowed(action, "it does not apply to a user."));
        }
    }

    private async Task<Result> ApplyToGuideAsync(
        Guid id, ModerationAction action, CancellationToken cancellationToken)
    {
        var profile = await _context.Set<GuideProfile>()
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted, cancellationToken);

        if (profile is null)
        {
            return Result.Failure(ModerationErrors.TargetNotFound(ReportTargetType.Guide, id));
        }

        switch (action)
        {
            case ModerationAction.Warn:
                // A warning does not change the profile; it is recorded in the audit log.
                return Result.Success();

            case ModerationAction.Suspend:
                profile.Suspend();
                return Result.Success();

            default:
                return Result.Failure(ModerationErrors.ActionNotAllowed(action, "it does not apply to a guide."));
        }
    }
}
