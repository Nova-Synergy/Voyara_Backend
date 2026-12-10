using FluentValidation;

namespace Voyara.Application.Community.Commands.ConvertApprovedSuggestionToDraft;

public sealed class ConvertApprovedSuggestionToDraftCommandValidator : AbstractValidator<ConvertApprovedSuggestionToDraftCommand>
{
    public ConvertApprovedSuggestionToDraftCommandValidator()
    {
        RuleFor(command => command.SuggestionId).NotEmpty();
        RuleFor(command => command.CityId).NotEmpty();
        RuleFor(command => command.CategoryId).NotEmpty();
        RuleFor(command => command.EstimatedVisitMinutes).InclusiveBetween(1, 1440);
    }
}
