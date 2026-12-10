using MediatR;
using Voyara.Application.Community.DTOs;
using Voyara.Application.DTOs;
using Voyara.Domain.Repositories.Catalog;
using Voyara.Domain.Repositories.Community;
using Voyara.Domain.Enums;
using Voyara.SharedKernel.Results;

namespace Voyara.Application.Community.Queries.GetDestinationReviews;

/// <summary>
/// Handles retrieval of public, approved destination reviews.
/// </summary>
public sealed class GetDestinationReviewsQueryHandler
    : IRequestHandler<
        GetDestinationReviewsQuery,
        Result<PagedResult<PublicReviewResponse>>>
{
    private readonly IReviewRepository _reviewRepository;
    private readonly IDestinationRepository _destinationRepository;

    /// <summary>
    /// Initializes a new instance of the <see cref="GetDestinationReviewsQueryHandler"/> class.
    /// </summary>
    /// <param name="reviewRepository">The repository used to query and count approved reviews.</param>
    /// <param name="destinationRepository">The repository used to verify destination existence.</param>
    public GetDestinationReviewsQueryHandler(
        IReviewRepository reviewRepository,
        IDestinationRepository destinationRepository)
    {
        _reviewRepository = reviewRepository;
        _destinationRepository = destinationRepository;
    }

    /// <summary>
    /// Processes the <see cref="GetDestinationReviewsQuery"/> to validate the destination identifier,
    /// confirm the destination exists, and return the requested page of approved reviews.
    /// </summary>
    /// <param name="request">The query containing the destination identifier and pagination parameters.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    /// A <see cref="Result{TValue}"/> containing a <see cref="PagedResult{T}"/> of <see cref="PublicReviewResponse"/>
    /// items if the request is valid and the destination exists; otherwise, a validation or not-found failure result.
    /// </returns>
    public async Task<Result<PagedResult<PublicReviewResponse>>> Handle(
        GetDestinationReviewsQuery request,
        CancellationToken cancellationToken)
    {
        if (request.DestinationId == Guid.Empty)
        {
            return Result.Failure<PagedResult<PublicReviewResponse>>(
                Error.Validation(
                    "Destination.InvalidId",
                    "A valid destination identifier is required."));
        }

        var destination = await _destinationRepository.GetByIdAsync(
            request.DestinationId,
            cancellationToken);

        if (destination is null || destination.Status != DestinationStatus.Published)
        {
            return Result.Failure<PagedResult<PublicReviewResponse>>(
                Error.NotFound(
                    "Destination.NotFound",
                    "The requested destination was not found."));
        }

        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var skip = (int)Math.Min(
            (long)(page - 1) * pageSize,
            int.MaxValue);

        var reviews = await _reviewRepository.GetApprovedByDestinationAsync(
            request.DestinationId,
            skip,
            pageSize,
            cancellationToken);

        var totalCount = await _reviewRepository.CountApprovedByDestinationAsync(
            request.DestinationId,
            cancellationToken);

        IReadOnlyList<PublicReviewResponse> items = reviews
            .Select(PublicReviewResponse.From)
            .ToList();

        var response = new PagedResult<PublicReviewResponse>(
            items,
            totalCount,
            page,
            pageSize);

        return Result.Success(response);
    }
}