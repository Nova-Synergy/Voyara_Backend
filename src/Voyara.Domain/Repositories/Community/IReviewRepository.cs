
using Voyara.Domain.Entities.Community;

namespace Voyara.Domain.Repositories.Community;

/// <summary>
/// Defines persistence operations for review aggregates.
/// </summary>
public interface IReviewRepository
{
    /// <summary>Retrieves a review by its identifier.</summary>
    Task<Review?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves a review belonging to a specific user.</summary>
    Task<Review?> GetByIdForUserAsync(
        Guid reviewId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves all reviews created by a user.</summary>
    Task<IReadOnlyList<Review>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves one page of reviews created by a user.</summary>
    Task<IReadOnlyList<Review>> GetByUserAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    /// <summary>Counts active reviews created by a user.</summary>
    Task<int> CountByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves one page of approved, non-deleted reviews for a destination.
    /// Results are ordered by visit date and then identifier, newest first.
    /// </summary>
    Task<IReadOnlyList<Review>> GetApprovedByDestinationAsync(
        Guid destinationId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts approved, non-deleted reviews for a destination.
    /// </summary>
    Task<int> CountApprovedByDestinationAsync(
        Guid destinationId,
        CancellationToken cancellationToken = default);

    /// <summary>Adds a review aggregate to the persistence context.</summary>
    void Add(Review review);

    /// <summary>
    /// Gets the average rating and count of approved reviews for a destination.
    /// Soft-deleted reviews are excluded by the persistence query filter.
    /// </summary>
    Task<(double AverageRating, int ReviewCount)> GetApprovedStatisticsByDestinationAsync(
        Guid destinationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves one page of approved reviews for a destination.
    /// Soft-deleted reviews are excluded by the persistence query filter.
    /// </summary>
    Task<IReadOnlyList<Review>> GetApprovedByDestinationAsync(
        Guid destinationId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts approved, non-deleted reviews for a destination.
    /// </summary>
    Task<int> CountApprovedByDestinationAsync(
        Guid destinationId,
        CancellationToken cancellationToken = default);
}
