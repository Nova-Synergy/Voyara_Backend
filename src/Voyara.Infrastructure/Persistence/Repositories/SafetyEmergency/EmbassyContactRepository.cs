using Microsoft.EntityFrameworkCore;
using Voyara.Application.SafetyEmergency;
using Voyara.Domain.Entities.LocalInfo;

namespace Voyara.Infrastructure.Persistence.Repositories.SafetyEmergency;

/// <summary>EF Core implementation of <see cref="IEmbassyContactRepository"/>.</summary>
public sealed class EmbassyContactRepository : IEmbassyContactRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the repository.</summary>
    public EmbassyContactRepository(VoyaraDbContext context) => _context = context;

    /// <inheritdoc />
    public Task<EmbassyContact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _context.Set<EmbassyContact>().FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<EmbassyContact> Items, int TotalCount)> ListAsync(
        string? hostCountryCode, string? nationalityCode, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _context.Set<EmbassyContact>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(hostCountryCode))
        {
            query = query.Where(e => e.HostCountryCode == hostCountryCode);
        }

        if (!string.IsNullOrWhiteSpace(nationalityCode))
        {
            query = query.Where(e => e.RepresentedNationalityCode == nationalityCode);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(e => e.HostCountryCode).ThenBy(e => e.RepresentedNationalityCode).ThenBy(e => e.Name).ThenBy(e => e.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EmbassyContact>> ListByHostCountryAsync(
        string hostCountryCode, string? nationalityCode, CancellationToken cancellationToken = default)
    {
        var query = _context.Set<EmbassyContact>().AsNoTracking().Where(e => e.HostCountryCode == hostCountryCode);
        if (!string.IsNullOrWhiteSpace(nationalityCode))
        {
            query = query.Where(e => e.RepresentedNationalityCode == nationalityCode);
        }

        return await query.OrderBy(e => e.RepresentedNationalityCode).ThenBy(e => e.Name).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Add(EmbassyContact contact) => _context.Set<EmbassyContact>().Add(contact);
}
