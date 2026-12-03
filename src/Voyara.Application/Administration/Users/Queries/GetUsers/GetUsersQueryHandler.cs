using MediatR;
using Voyara.Application.DTOs;
using Voyara.Application.DTOs.Users;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Administration.Users.Queries.GetUsers;

public sealed class GetUsersQueryHandler
    : IRequestHandler<GetUsersQuery, Result<PagedResult<AdminUserListItemDto>>>
{
    private readonly IAdminUserReadRepository _readRepository;

    public GetUsersQueryHandler(IAdminUserReadRepository readRepository) => _readRepository = readRepository;

    public async Task<Result<PagedResult<AdminUserListItemDto>>> Handle(
        GetUsersQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var criteria = new AdminUserSearchCriteria(
            string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim(),
            string.IsNullOrWhiteSpace(request.Role) ? null : request.Role.Trim(),
            request.IsActive,
            string.IsNullOrWhiteSpace(request.Nationality) ? null : request.Nationality.Trim().ToUpperInvariant(),
            request.CreatedFrom,
            request.CreatedTo);

        return await _readRepository.SearchAsync(criteria, page, pageSize, cancellationToken);
    }
}
