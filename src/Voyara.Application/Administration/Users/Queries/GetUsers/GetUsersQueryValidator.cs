using FluentValidation;

namespace Voyara.Application.Administration.Users.Queries.GetUsers;

public sealed class GetUsersQueryValidator : AbstractValidator<GetUsersQuery>
{
    public GetUsersQueryValidator()
    {
        RuleFor(x => x.Role).MaximumLength(50).When(x => !string.IsNullOrWhiteSpace(x.Role));
        RuleFor(x => x.Nationality).Length(2).When(x => !string.IsNullOrWhiteSpace(x.Nationality))
            .WithMessage("Nationality must be a two-letter country code.");
        RuleFor(x => x.CreatedTo).GreaterThanOrEqualTo(x => x.CreatedFrom!.Value)
            .When(x => x.CreatedFrom.HasValue && x.CreatedTo.HasValue)
            .WithMessage("The registration end date cannot be earlier than the start date.");
    }
}
