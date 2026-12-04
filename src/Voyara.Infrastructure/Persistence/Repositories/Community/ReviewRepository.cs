
using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Community;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Community;

namespace Voyara.Infrastructure.Persistence.Repositories.Community;

/// <summary>
/// EF Core implementation of the review repository.
/// </summary>
public sealed class ReviewRepository : IReviewRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Initializes the repository.</summary>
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
        return _context.Reviews
            .Include(review => review.Photos)
            .FirstOrDefaultAsync(
                review =>
                    review.Id == reviewId &&
                    review.UserId == userId,
                cancellationToken);
    }

    /// <inheritdoc />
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
            .Skip(Math.Max(0, skip))
            .Take(Math.Max(1, take))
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
                review.Status == ReviewStatus.Approved &&
                !review.IsDeleted)
            .OrderByDescending(review => review.VisitDate)
            .ThenByDescending(review => review.Id)
            .Skip(Math.Max(0, skip))
            .Take(Math.Max(1, take))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<int> CountApprovedByDestinationAsync(
        Guid destinationId,
        CancellationToken cancellationToken = default)
    {
        return _context.Reviews
            .CountAsync(
                review =>
                    review.DestinationId == destinationId &&
                    review.Status == ReviewStatus.Approved &&
                    !review.IsDeleted,
                cancellationToken);
    }

    /// <inheritdoc />
    public void Add(Review review)
    {
        _context.Reviews.Add(review);
    }
}
