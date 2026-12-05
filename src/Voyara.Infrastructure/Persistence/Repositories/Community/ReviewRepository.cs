using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Community;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Community;
using Voyara.Infrastructure.Persistence;

namespace Voyara.Infrastructure.Persistence.Repositories.Community;

/// <summary>
/// EF Core implementation of the review repository.
/// </summary>
public sealed class ReviewRepository : IReviewRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReviewRepository"/> class.
    /// </summary>
    /// <param name="context">The database context used for community persistence.</param>
    public ReviewRepository(VoyaraDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public Task<Review?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _context.Reviews
            .Include(review => review.Photos)
            .FirstOrDefaultAsync(
                review => review.Id == id,
                cancellationToken);
    }

    /// <inheritdoc />
    public Task<Review?> GetByIdForUserAsync(
        Guid reviewId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        // Tracking is required because the caller modifies the aggregate.
        return _context.Reviews
            .Include(review => review.Photos)
            .FirstOrDefaultAsync(
                review =>
                    review.Id == reviewId &&
                    review.UserId == userId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Review>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Reviews
            .AsNoTracking()
            .Include(review => review.Photos)
            .Where(review => review.UserId == userId)
            .OrderByDescending(review => review.VisitDate)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Review>> GetByUserAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await _context.Reviews
            .AsNoTracking()
            .Include(review => review.Photos)
            .Where(review => review.UserId == userId)
            .OrderByDescending(review => review.VisitDate)
            .ThenByDescending(review => review.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<int> CountByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.Reviews
            .CountAsync(
                review => review.UserId == userId,
                cancellationToken);
    }

    /// <inheritdoc />
    public async Task<(double AverageRating, int ReviewCount)> GetApprovedStatisticsByDestinationAsync(
        Guid destinationId,
        CancellationToken cancellationToken = default)
    {
        var statistics = await _context.Reviews
            .Where(review =>
                review.DestinationId == destinationId &&
                review.Status == ReviewStatus.Approved)
            .GroupBy(review => review.DestinationId)
            .Select(group => new
            {
                AverageRating = group.Average(review => (double)review.Rating),
                ReviewCount = group.Count()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return statistics is null
            ? (0d, 0)
            : (statistics.AverageRating, statistics.ReviewCount);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Review>> GetApprovedByDestinationAsync(
        Guid destinationId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await _context.Reviews
            .AsNoTracking()
            .Include(review => review.Photos)
            .Where(review =>
                review.DestinationId == destinationId &&
                review.Status == ReviewStatus.Approved)
            .OrderByDescending(review => review.VisitDate)
            .ThenByDescending(review => review.CreatedAt)
            .ThenByDescending(review => review.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<int> CountApprovedByDestinationAsync(
        Guid destinationId,
        CancellationToken cancellationToken = default)
    {
        return _context.Reviews.CountAsync(
            review =>
                review.DestinationId == destinationId &&
                review.Status == ReviewStatus.Approved,
            cancellationToken);
    }

    /// <inheritdoc />
    public void Add(Review review)
    {
        _context.Reviews.Add(review);
    }
}
