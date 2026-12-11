using Microsoft.EntityFrameworkCore;
using Voyara.Application.CultureRules;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Enums;

namespace Voyara.Infrastructure.Persistence.Repositories.Culture_Rules;

/// <summary>EF Core implementation of <see cref="IRuleScopeLookup"/>.</summary>
public sealed class RuleScopeLookup : IRuleScopeLookup
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the lookup.</summary>
    public RuleScopeLookup(VoyaraDbContext context) => _context = context;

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
    public async Task<DestinationScopeInfo?> GetDestinationAsync(Guid destinationId, CancellationToken cancellationToken = default)
    {
        var row = await _context.Destinations
            .AsNoTracking()
            .Where(d => d.Id == destinationId)
            .Join(_context.Cities, d => d.CityId, c => c.Id,
                (d, c) => new { d.Id, d.CityId, c.CountryId, d.Status })
            .FirstOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new DestinationScopeInfo(row.Id, row.CityId, row.CountryId, row.Status == DestinationStatus.Published);
    }
}
