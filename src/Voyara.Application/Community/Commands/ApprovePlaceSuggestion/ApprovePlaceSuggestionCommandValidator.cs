using FluentValidation;

namespace Voyara.Application.Community.Commands.ApprovePlaceSuggestion;

public sealed class ApprovePlaceSuggestionCommandValidator : AbstractValidator<ApprovePlaceSuggestionCommand>
{
    public ApprovePlaceSuggestionCommandValidator()
    {
        RuleFor(command => command.SuggestionId).NotEmpty();
        RuleFor(command => command.Reason).MaximumLength(1000);
    }
}
