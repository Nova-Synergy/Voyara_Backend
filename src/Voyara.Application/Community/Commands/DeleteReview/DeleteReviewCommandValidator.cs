using FluentValidation;

namespace Voyara.Application.Community.Commands.DeleteReview;

/// <summary>
/// Validates review deletion requests.
/// </summary>
public sealed class DeleteReviewCommandValidator
    : AbstractValidator<DeleteReviewCommand>
{
    public DeleteReviewCommandValidator()
    {
        RuleFor(x => x.ReviewId)
            .NotEmpty();
    }
}