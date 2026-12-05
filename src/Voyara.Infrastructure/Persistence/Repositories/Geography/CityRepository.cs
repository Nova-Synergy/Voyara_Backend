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

    /// <inheritdoc />
    public async Task<IReadOnlyList<City>> GetAllAsync(
        int? countryId = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Cities.AsNoTracking().Include(city => city.Country).AsQueryable();

        if (countryId.HasValue)
        {
            query = query.Where(city => city.CountryId == countryId.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(city => city.IsActive == isActive.Value);
        }

        return await query.OrderBy(city => city.Id).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<City?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => GetByIdWithCountryAsync(id, cancellationToken);

    /// <inheritdoc />
    public Task<City?> GetByIdWithCountryAsync(Guid id, CancellationToken cancellationToken = default)
        => _context.Cities
            .Include(city => city.Country)
            .FirstOrDefaultAsync(city => city.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
        => _context.Cities.AnyAsync(city => city.Id == id, cancellationToken);
}
