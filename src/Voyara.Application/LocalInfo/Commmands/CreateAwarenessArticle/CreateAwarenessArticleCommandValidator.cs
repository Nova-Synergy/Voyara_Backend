using FluentValidation;

namespace Voyara.Application.LocalInfo.Commands.CreateAwarenessArticle;

public sealed class CreateAwarenessArticleCommandValidator
    : AbstractValidator<CreateAwarenessArticleCommand>
{
    public CreateAwarenessArticleCommandValidator()
    {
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