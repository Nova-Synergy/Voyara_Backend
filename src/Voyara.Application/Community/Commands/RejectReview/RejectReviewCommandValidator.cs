using FluentValidation;

namespace Voyara.Application.Community.Commands.RejectReview;

/// <summary>Validates review rejection requests.</summary>
public sealed class RejectReviewCommandValidator
    : AbstractValidator<RejectReviewCommand>
{
    public RejectReviewCommandValidator()
    {
        RuleFor(x => x.ReviewId)
            .NotEmpty();

        RuleFor(x => x.Reason)
            .NotEmpty()
            .MaximumLength(500);
    }
}
