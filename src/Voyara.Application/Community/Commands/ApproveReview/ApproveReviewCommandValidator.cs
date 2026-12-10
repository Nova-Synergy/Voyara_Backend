using FluentValidation;

namespace Voyara.Application.Community.Commands.ApproveReview;

/// <summary>Validates review approval requests.</summary>
public sealed class ApproveReviewCommandValidator
    : AbstractValidator<ApproveReviewCommand>
{
    public ApproveReviewCommandValidator()
    {
        RuleFor(x => x.ReviewId)
            .NotEmpty();
    }
}
