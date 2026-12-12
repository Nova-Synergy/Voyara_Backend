using MediatR;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Community.Queries.GetAdminReviews;

public sealed class GetAdminReviewsQueryHandler : IRequestHandler<GetAdminReviewsQuery, Result<PagedResult<AdminReviewResponse>>>
{
    private readonly IAdminReviewReadRepository _reviews;
    public GetAdminReviewsQueryHandler(IAdminReviewReadRepository reviews) => _reviews = reviews;

    public async Task<Result<PagedResult<AdminReviewResponse>>> Handle(GetAdminReviewsQuery request, CancellationToken cancellationToken)
    {
        if (request.Page < 1 || request.PageSize is < 1 or > 100 || request.MinimumRating is < 1 or > 5)
            return Result.Failure<PagedResult<AdminReviewResponse>>(Error.Validation("Review.InvalidPage", "Review filters are outside the allowed range."));

        return await _reviews.SearchAsync(request.Status, request.Search, request.MinimumRating,
            request.Page, request.PageSize, cancellationToken);
    }
}
