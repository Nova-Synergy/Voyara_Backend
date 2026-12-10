using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.Community.DTOs;
using Voyara.Application.DTOs;

namespace Voyara.Application.Community.Queries.GetDestinationReviews;

/// <summary>
/// Query to retrieve a paged list of approved reviews for a published destination.
/// </summary>
/// <param name="DestinationId">The unique identifier of the destination whose reviews are requested.</param>
/// <param name="Page">The one-based page number to retrieve. Defaults to <c>1</c>.</param>
/// <param name="PageSize">The maximum number of reviews per page. Defaults to <c>10</c>.</param>
public sealed record GetDestinationReviewsQuery(
    Guid DestinationId,
    int Page = 1,
    int PageSize = 10)
    : IQuery<PagedResult<ReviewResponse>>;