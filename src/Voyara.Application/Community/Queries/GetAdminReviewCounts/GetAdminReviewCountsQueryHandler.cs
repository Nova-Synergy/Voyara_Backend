using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs;
using Voyara.Domain.Enums;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Community.Queries.GetAdminReviewCounts;

public sealed class GetAdminReviewCountsQueryHandler : IRequestHandler<GetAdminReviewCountsQuery, Result<ReviewCountsResponse>>
{
    private readonly IAdminReviewReadRepository _reviews;
    public GetAdminReviewCountsQueryHandler(IAdminReviewReadRepository reviews) => _reviews = reviews;
    public async Task<Result<ReviewCountsResponse>> Handle(GetAdminReviewCountsQuery request, CancellationToken cancellationToken)
    {
        var counts = await _reviews.GetCountsAsync(cancellationToken);
        return new ReviewCountsResponse(
            counts.GetValueOrDefault(ReviewStatus.Pending), counts.GetValueOrDefault(ReviewStatus.Approved),
            counts.GetValueOrDefault(ReviewStatus.Rejected), counts.GetValueOrDefault(ReviewStatus.Reported),
            counts.GetValueOrDefault(ReviewStatus.Hidden));
    }
}
