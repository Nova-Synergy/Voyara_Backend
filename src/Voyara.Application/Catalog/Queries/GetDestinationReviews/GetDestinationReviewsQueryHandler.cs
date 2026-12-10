using MediatR;
using Voyara.Application.Community.DTOs;
using Voyara.Application.DTOs;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.Community;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Community.Queries.GetDestinationReviews;

/// <summary>
/// Handles retrieving a paged list of approved reviews for a published destination.
/// </summary>
public sealed class GetDestinationReviewsQueryHandler
    : IRequestHandler<GetDestinationReviewsQuery, Result<PagedResult<ReviewResponse>>>
{
    private const int MaxPageSize = 100;

    private readonly IDestinationRepository _destinationRepository;
    private readonly IReviewRepository _reviewRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetDestinationReviewsQueryHandler"/> class.
    /// </summary>
    /// <param name="destinationRepository">The repository used to retrieve destination aggregates.</param>
    /// <param name="reviewRepository">The repository used to query and count approved reviews.</param>
    public GetDestinationReviewsQueryHandler(
        IDestinationRepository destinationRepository,
        IReviewRepository reviewRepository)
    {
        _destinationRepository = destinationRepository;
        _reviewRepository = reviewRepository;
    }

    /// <summary>
    /// Processes the <see cref="GetDestinationReviewsQuery"/> to verify that the destination
    /// is published within an active city and country and return the requested page of approved reviews.
    /// </summary>
    /// <param name="request">The query containing the destination identifier and pagination parameters.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    /// A <see cref="Result{TValue}"/> containing a <see cref="PagedResult{T}"/> of <see cref="ReviewResponse"/>
    /// items if the destination is found and active; otherwise, a not-found failure result.
    /// </returns>
    public async Task<Result<PagedResult<ReviewResponse>>> Handle(
        GetDestinationReviewsQuery request,
        CancellationToken cancellationToken)
    {
        var destination = await _destinationRepository.GetByIdAsync(
            request.DestinationId,
            cancellationToken);

        if (destination is null ||
            destination.Status != DestinationStatus.Published ||
            !destination.City.IsActive ||
            !destination.City.Country.IsActive)
        {
            return Result.Failure<PagedResult<ReviewResponse>>(
                Error.NotFound(
                    "Destination.NotFound",
                    $"Destination '{request.DestinationId}' was not found."));
        }

        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);

        // Use long arithmetic to avoid overflow for unusually large page numbers.
        var skip = (int)Math.Min(
            ((long)page - 1) * pageSize,
            int.MaxValue);

        var reviews = await _reviewRepository.GetApprovedByDestinationAsync(
            request.DestinationId,
            skip,
            pageSize,
            cancellationToken);

        var totalCount = await _reviewRepository.CountApprovedByDestinationAsync(
            request.DestinationId,
            cancellationToken);

        var response = new PagedResult<ReviewResponse>(
            reviews.Select(ReviewResponse.From).ToList(),
            totalCount,
            page,
            pageSize);

        return Result.Success(response);
    }
}