using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Repositories.LocalInfo;

namespace Voyara.Infrastructure.Persistence.Repositories.LocalInfo;

/// <summary>EF Core implementation of <see cref="IEmbassyContactRepository"/>.</summary>
public sealed class EmbassyContactRepository : IEmbassyContactRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the repository.</summary>
    public EmbassyContactRepository(VoyaraDbContext context) => _context = context;

    /// <inheritdoc />
    public async Task<IReadOnlyList<EmbassyContact>> ListAsync(
        IReadOnlyCollection<string> hostCountryCodes,
        string? nationalityCode,
        CancellationToken cancellationToken = default)
    {
        IQueryable<EmbassyContact> query = _context.EmbassyContacts.AsNoTracking();

        var hosts = hostCountryCodes.Select(c => c.Trim().ToUpperInvariant()).Distinct().ToList();
        if (hosts.Count > 0)
            query = query.Where(e => hosts.Contains(e.HostCountryCode));

        if (!string.IsNullOrWhiteSpace(nationalityCode))
        {
            var nationality = nationalityCode.Trim().ToUpperInvariant();
            query = query.Where(e => e.RepresentedNationalityCode == nationality);
        }

        return await query
            .OrderBy(e => e.HostCountryCode)
            .ThenBy(e => e.Name)
            .ToListAsync(cancellationToken);
    }
}
