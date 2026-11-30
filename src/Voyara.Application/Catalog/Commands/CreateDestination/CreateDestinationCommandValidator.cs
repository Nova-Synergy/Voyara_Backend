using FluentValidation;

namespace Voyara.Application.Catalog.Commands.CreateDestination;

public sealed class CreateDestinationCommandValidator : AbstractValidator<CreateDestinationCommand>
{
    private const int MaxVisitMinutes = 24 * 60;

    public CreateDestinationCommandValidator()
    {
        RuleFor(command => command.Name)
            .NotEmpty()
            .MaximumLength(200);
        RuleFor(command => command.Description)
            .MaximumLength(4000);
        RuleFor(command => command.Latitude)
            .InclusiveBetween(-90d, 90d);
        RuleFor(command => command.Longitude)
            .InclusiveBetween(-180d, 180d);
        RuleFor(command => command.CityId)
            .GreaterThan(0);
        RuleFor(command => command.CategoryId)
            .NotEmpty();
        RuleFor(command => command.EstimatedVisitMinutes)
            .InclusiveBetween(1, MaxVisitMinutes);
    }
}
