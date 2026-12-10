using FluentValidation;
using Voyara.Domain.Entities.Moderation;

namespace Voyara.Application.Moderation.Queries.GetReports;

/// <summary>Validates the report listing filters and paging.</summary>
public sealed class GetReportsQueryValidator : AbstractValidator<GetReportsQuery>
{
    /// <summary>Defines the rules.</summary>
    public GetReportsQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum()
            .WithMessage("The report status filter is invalid.");

        RuleFor(x => x.TargetType).IsInEnum()
            .WithMessage("The report target type filter is invalid.");

        RuleFor(x => x.ActionTaken).IsInEnum()
            .WithMessage("The moderation action filter is invalid.");

        RuleFor(x => x.Reason).MaximumLength(Report.MaxReasonLength)
            .WithMessage($"The reason filter cannot exceed {Report.MaxReasonLength} characters.");

        RuleFor(x => x.CreatedTo).GreaterThanOrEqualTo(x => x.CreatedFrom!.Value)
            .When(x => x.CreatedFrom.HasValue && x.CreatedTo.HasValue)
            .WithMessage("The end date cannot be earlier than the start date.");

        RuleFor(x => x.Page).GreaterThanOrEqualTo(1)
            .WithMessage("The page number must be at least 1.");

        RuleFor(x => x.PageSize).InclusiveBetween(1, 100)
            .WithMessage("The page size must be between 1 and 100.");
    }
}
