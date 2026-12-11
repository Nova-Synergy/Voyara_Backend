using Microsoft.EntityFrameworkCore;
using Voyara.Application.SafetyEmergency;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Enums;

namespace Voyara.Infrastructure.Persistence.Repositories.SafetyEmergency;

/// <summary>EF Core implementation of <see cref="ISafetyScopeLookup"/>.</summary>
public sealed class SafetyScopeLookup : ISafetyScopeLookup
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the lookup.</summary>
    public SafetyScopeLookup(VoyaraDbContext context) => _context = context;

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(RuleScope scope, CancellationToken cancellationToken = default)
    {
        switch (scope.Type)
        {
            case ScopeType.Destination when Guid.TryParse(scope.TargetId, out var destinationId):
                return await _context.Destinations.AnyAsync(d => d.Id == destinationId, cancellationToken);
            case ScopeType.City when Guid.TryParse(scope.TargetId, out var cityId):
                return await _context.Cities.AnyAsync(c => c.Id == cityId, cancellationToken);
            case ScopeType.Country when int.TryParse(scope.TargetId, out var countryId):
                return await _context.Countries.AnyAsync(c => c.Id == countryId, cancellationToken);
            default:
                return false;
        }
    }

    /// <inheritdoc />
    public async Task<SafetyDestinationInfo?> GetDestinationAsync(Guid destinationId, CancellationToken cancellationToken = default)
    {
        var row = await _context.Destinations
            .AsNoTracking()
            .Where(d => d.Id == destinationId)
            .Join(_context.Cities, d => d.CityId, c => c.Id, (d, c) => new { d.Id, d.CityId, c.CountryId, d.Status })
            .Join(_context.Countries, x => x.CountryId, k => k.Id, (x, k) => new { x.Id, x.CityId, x.CountryId, x.Status, k.IsoCode })
            .FirstOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new SafetyDestinationInfo(row.Id, row.CityId, row.CountryId, row.IsoCode, row.Status == DestinationStatus.Published);
    }
}
