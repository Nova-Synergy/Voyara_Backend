using FluentValidation;
using Voyara.Domain.Entities.Moderation;

namespace Voyara.Application.Moderation.Queries.GetAuditLogs;

/// <summary>Validates the audit log listing filters and paging.</summary>
public sealed class GetAuditLogsQueryValidator : AbstractValidator<GetAuditLogsQuery>
{
    /// <summary>Defines the rules.</summary>
    public GetAuditLogsQueryValidator()
    {
        RuleFor(x => x.TargetType).MaximumLength(AuditLog.MaxTargetTypeLength)
            .WithMessage($"The target type filter cannot exceed {AuditLog.MaxTargetTypeLength} characters.");

        RuleFor(x => x.TargetId).MaximumLength(AuditLog.MaxTargetIdLength)
            .WithMessage($"The target id filter cannot exceed {AuditLog.MaxTargetIdLength} characters.");

        RuleFor(x => x.Action).MaximumLength(AuditLog.MaxActionLength)
            .WithMessage($"The action filter cannot exceed {AuditLog.MaxActionLength} characters.");

        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From!.Value)
            .When(x => x.From.HasValue && x.To.HasValue)
            .WithMessage("The end date cannot be earlier than the start date.");

        RuleFor(x => x.Page).GreaterThanOrEqualTo(1)
            .WithMessage("The page number must be at least 1.");

        RuleFor(x => x.PageSize).InclusiveBetween(1, 100)
            .WithMessage("The page size must be between 1 and 100.");
    }
}
