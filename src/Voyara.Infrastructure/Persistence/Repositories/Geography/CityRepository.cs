using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Geography;
using Voyara.Domain.Repositories.Geography;

namespace Voyara.Infrastructure.Persistence.Repositories.Geography;

public sealed class CityRepository : ICityRepository
{
    private readonly VoyaraDbContext _context;

    public CityRepository(VoyaraDbContext Context)
    {
        _context = Context;
    }

    public Task<bool> ExistsAsync(Guid cityId, CancellationToken cancellationToken = default)
    {
        return _context.Cities.AnyAsync(c => c.Id == cityId, cancellationToken);
    }
}
