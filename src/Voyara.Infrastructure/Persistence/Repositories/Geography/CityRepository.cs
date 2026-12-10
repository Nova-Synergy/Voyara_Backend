using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Geography;
using Voyara.Domain.Repositories.Geography;

namespace Voyara.Infrastructure.Persistence.Repositories.Geography;

public sealed class CityRepository : ICityRepository
{
    private readonly VoyaraDbContext _context;

    public CityRepository(VoyaraDbContext context)
    {
        _context = context;
    }

    public Task<City?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _context.Cities
            .Include(city => city.Country)
            .FirstOrDefaultAsync(city => city.Id == id, cancellationToken);
    }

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
