using MediatR;
using Voyara.Application.DTOs.Users;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Users.Queries.GetUserDetails;

public sealed class GetUserDetailsQueryHandler : IRequestHandler<GetUserDetailsQuery, Result<AdminUserDetailsDto>>
{
    private readonly IAdminUserReadRepository _readRepository;

    public GetUserDetailsQueryHandler(IAdminUserReadRepository readRepository) => _readRepository = readRepository;

    public async Task<Result<AdminUserDetailsDto>> Handle(
        GetUserDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var details = await _readRepository.GetDetailsAsync(request.UserId, cancellationToken);
        if (details is null)
        {
            return Result.Failure<AdminUserDetailsDto>(UserErrors.NotFound);
        }

        return Result.Success(details);
    }
}
