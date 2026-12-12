using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;
using Voyara.Domain.Enums;

namespace Voyara.Application.Community.Queries.GetAdminReviews;

public sealed record GetAdminReviewsQuery(ReviewStatus? Status, string? Search, int? MinimumRating, int Page, int PageSize)
    : IQuery<PagedResult<AdminReviewResponse>>;
