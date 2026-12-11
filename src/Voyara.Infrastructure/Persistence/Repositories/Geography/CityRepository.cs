using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Geography;
using Voyara.Domain.Repositories.Geography;

namespace Voyara.Infrastructure.Persistence.Repositories.Geography;

/// <summary>EF Core implementation of the read-side city lookups.</summary>
public sealed class CityRepository : ICityRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the repository.</summary>
    public CityRepository(VoyaraDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<City>> GetAllAsync(
        int? countryId = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Cities.AsNoTracking();

        if (countryId.HasValue)
        {
            query = query.Where(c => c.CountryId == countryId.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(c => c.IsActive == isActive.Value);
        }

        return await query
            .OrderBy(c => c.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<City?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
        => _context.Cities
            .Include(c => c.Country)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<City?> GetByIdWithCountryAsync(
        Guid id,
        CancellationToken cancellationToken = default)
        => _context.Cities
            .AsNoTracking()
            .Include(c => c.Country)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(Guid cityId, CancellationToken cancellationToken = default)
        => _context.Cities.AnyAsync(c => c.Id == cityId, cancellationToken);
}
