using FluentValidation;

namespace Voyara.Application.Catalog.Commands.CreateDestination;

public sealed class CreateDestinationCommandValidator : AbstractValidator<CreateDestinationCommand>
{
    private const int MaxVisitMinutes = 24 * 60;

    public CreateDestinationCommandValidator()
    {
        RuleFor(x => x.CityId).NotEmpty();
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.EstimatedVisitMinutes).InclusiveBetween(1, 1440);
        RuleFor(x => x.LanguageCode).NotEmpty().MaximumLength(10);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(4000).When(x => x.Description is not null);
        RuleFor(x => x.CultureNotes).MaximumLength(4000).When(x => x.CultureNotes is not null);
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);
    }
}
