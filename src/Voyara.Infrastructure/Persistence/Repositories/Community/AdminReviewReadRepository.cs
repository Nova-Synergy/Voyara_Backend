using Microsoft.EntityFrameworkCore;
using Voyara.Application.Abstractions;
using Voyara.Application.DTOs;
using Voyara.Domain.Enums;

namespace Voyara.Infrastructure.Persistence.Repositories.Community;

public sealed class AdminReviewReadRepository : IAdminReviewReadRepository
{
    private readonly VoyaraDbContext _context;
    public AdminReviewReadRepository(VoyaraDbContext context) => _context = context;

    public async Task<PagedResult<AdminReviewResponse>> SearchAsync(
        ReviewStatus? status, string? search, int? minimumRating, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = from review in _context.Reviews.AsNoTracking()
                    join user in _context.Users.AsNoTracking() on review.UserId equals user.Id
                    join destination in _context.Destinations.AsNoTracking() on review.DestinationId equals destination.Id
                    join city in _context.Cities.AsNoTracking() on destination.CityId equals city.Id
                    join country in _context.Countries.AsNoTracking() on city.CountryId equals country.Id
                    select new { review, user, destination, country };

        if (status.HasValue) query = query.Where(row => row.review.Status == status.Value);
        if (minimumRating.HasValue) query = query.Where(row => row.review.Rating >= minimumRating.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(row => row.review.Text.ToLower().Contains(term) ||
                row.user.FullName.ToLower().Contains(term) ||
                row.destination.Translations.Any(translation => translation.Name.ToLower().Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderByDescending(row => row.review.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(row => new AdminReviewResponse(
                row.review.Id,
                row.review.Rating,
                row.review.Text.Length > 90 ? row.review.Text.Substring(0, 87) + "..." : row.review.Text,
                row.review.Text,
                row.user.FullName,
                row.user.Id,
                row.destination.Translations.OrderBy(translation => translation.LanguageCode == "en" ? 0 : 1)
                    .Select(translation => translation.Name).FirstOrDefault() ?? "",
                row.country.IsoCode,
                row.review.CreatedAt,
                row.review.Status.ToString().ToLower()))
            .ToListAsync(cancellationToken);

        return new PagedResult<AdminReviewResponse>(rows, total, page, pageSize);
    }

    public async Task<IReadOnlyDictionary<ReviewStatus, int>> GetCountsAsync(CancellationToken cancellationToken = default)
        => await _context.Reviews.AsNoTracking()
            .GroupBy(review => review.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Status, row => row.Count, cancellationToken);
}
