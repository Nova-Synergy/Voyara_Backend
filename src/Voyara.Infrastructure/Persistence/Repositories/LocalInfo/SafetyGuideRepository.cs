using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Repositories.LocalInfo;

namespace Voyara.Infrastructure.Persistence.Repositories.LocalInfo;

/// <summary>EF Core implementation of <see cref="ISafetyGuideRepository"/>.</summary>
public sealed class SafetyGuideRepository : ISafetyGuideRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the repository.</summary>
    public SafetyGuideRepository(VoyaraDbContext context) => _context = context;

    /// <inheritdoc />
    public async Task<IReadOnlyList<SafetyGuide>> ListAsync(CancellationToken cancellationToken = default)
        => await _context.SafetyGuides
            .AsNoTracking()
            .OrderBy(g => g.Title)
            .ToListAsync(cancellationToken);
}
