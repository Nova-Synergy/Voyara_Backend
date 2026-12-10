using FluentValidation;

namespace Voyara.Application.Community.Commands.RejectPlaceSuggestion;

public sealed class RejectPlaceSuggestionCommandValidator : AbstractValidator<RejectPlaceSuggestionCommand>
{
    public RejectPlaceSuggestionCommandValidator()
    {
        RuleFor(command => command.SuggestionId).NotEmpty();
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(1000);
    }
}
