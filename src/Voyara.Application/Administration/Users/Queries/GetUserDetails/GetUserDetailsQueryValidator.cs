using FluentValidation;

namespace Voyara.Application.Administration.Users.Queries.GetUserDetails;

public sealed class GetUserDetailsQueryValidator : AbstractValidator<GetUserDetailsQuery>
{
    public GetUserDetailsQueryValidator() => RuleFor(x => x.UserId).NotEmpty();
}
