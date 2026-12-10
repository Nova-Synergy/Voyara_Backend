using Voyara.Domain.Entities.Community;

namespace Voyara.Application.Community.DTOs;

/// <summary>
/// Public information about an approved destination review.
/// </summary>
/// <param name="Id">The review identifier.</param>
/// <param name="DestinationId">The reviewed destination identifier.</param>
/// <param name="Rating">The rating, from one to five stars.</param>
/// <param name="Text">The review text.</param>
/// <param name="VisitDate">The date of the visit.</param>
/// <param name="CreatedAt">The review creation date.</param>
/// <param name="Photos">Photos attached to the review.</param>
public sealed record PublicReviewResponse(
    Guid Id,
    Guid DestinationId,
    int Rating,
    string Text,
    DateOnly VisitDate,
    DateTimeOffset? CreatedAt,
    IReadOnlyList<ReviewPhotoResponse> Photos)
{
    /// <summary>
    /// Maps an approved review to its public response representation.
    /// </summary>
    public static PublicReviewResponse From(Review review)
    {
        return new PublicReviewResponse(
            review.Id,
            review.DestinationId,
            review.Rating,
            review.Text,
            review.VisitDate,
            review.CreatedAt,
            review.Photos
                .Select(photo => new ReviewPhotoResponse(photo.Id, photo.Url))
                .ToList());
    }
}