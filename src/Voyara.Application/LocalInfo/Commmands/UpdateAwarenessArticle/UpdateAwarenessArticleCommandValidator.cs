using FluentValidation;

namespace Voyara.Application.LocalInfo.Commands.UpdateAwarenessArticle;

public sealed class UpdateAwarenessArticleCommandValidator
    : AbstractValidator<UpdateAwarenessArticleCommand>
{
    public UpdateAwarenessArticleCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();

        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Body)
            .NotEmpty();

        RuleFor(x => x.Topic)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Source)
            .NotEmpty()
            .MaximumLength(200);
    }
}