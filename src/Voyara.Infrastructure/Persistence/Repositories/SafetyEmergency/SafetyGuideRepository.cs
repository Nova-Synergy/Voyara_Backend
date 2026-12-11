using Microsoft.EntityFrameworkCore;
using Voyara.Application.SafetyEmergency;
using Voyara.Domain.Entities.LocalInfo;

namespace Voyara.Infrastructure.Persistence.Repositories.SafetyEmergency;

/// <summary>EF Core implementation of <see cref="ISafetyGuideRepository"/>.</summary>
public sealed class SafetyGuideRepository : ISafetyGuideRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the repository.</summary>
    public SafetyGuideRepository(VoyaraDbContext context) => _context = context;

    /// <inheritdoc />
    public Task<SafetyGuide?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _context.Set<SafetyGuide>().FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<SafetyGuide> Items, int TotalCount)> ListAsync(
        string? search, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Set<SafetyGuide>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(g => g.Title.Contains(search));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(g => g.Title).ThenBy(g => g.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SafetyGuide>> ListAllAsync(CancellationToken cancellationToken = default)
        => await _context.Set<SafetyGuide>().AsNoTracking().OrderBy(g => g.Title).ThenBy(g => g.Id).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(SafetyGuide guide) => _context.Set<SafetyGuide>().Add(guide);
}
