using Voyara.Application.DTOs;
using Voyara.Domain.Enums;

namespace Voyara.Application.Abstractions;

public interface IAdminReviewReadRepository
{
    Task<PagedResult<AdminReviewResponse>> SearchAsync(
        ReviewStatus? status, string? search, int? minimumRating, int page, int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<ReviewStatus, int>> GetCountsAsync(CancellationToken cancellationToken = default);
}
