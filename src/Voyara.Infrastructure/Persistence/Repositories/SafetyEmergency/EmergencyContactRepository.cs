using Microsoft.EntityFrameworkCore;
using Voyara.Application.SafetyEmergency;
using Voyara.Domain.Entities.Culture_Rules;
using Voyara.Domain.Entities.LocalInfo;
using Voyara.Domain.Enums;

namespace Voyara.Infrastructure.Persistence.Repositories.SafetyEmergency;

/// <summary>EF Core implementation of <see cref="IEmergencyContactRepository"/>.</summary>
public sealed class EmergencyContactRepository : IEmergencyContactRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the repository.</summary>
    public EmergencyContactRepository(VoyaraDbContext context) => _context = context;

    /// <inheritdoc />
    public Task<EmergencyContact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _context.Set<EmergencyContact>().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<(IReadOnlyList<EmergencyContact> Items, int TotalCount)> ListAsync(
        EmergencyType? type, ScopeType? scopeType, string? scopeId, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Set<EmergencyContact>().AsNoTracking();
        if (type is { } t)
        {
            query = query.Where(c => c.Type == t);
        }

        if (scopeType is { } st && !string.IsNullOrEmpty(scopeId))
        {
            query = query.Where(c => c.Scope.Type == st && c.Scope.TargetId == scopeId);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(c => c.Type).ThenBy(c => c.Name).ThenBy(c => c.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EmergencyContact>> ListByScopesAsync(
        IReadOnlyCollection<RuleScope> scopes, CancellationToken cancellationToken = default)
    {
        if (scopes.Count == 0)
        {
            return [];
        }

        var countryIds = TargetIds(scopes, ScopeType.Country);
        var cityIds = TargetIds(scopes, ScopeType.City);
        var destinationIds = TargetIds(scopes, ScopeType.Destination);

        return await _context.Set<EmergencyContact>()
            .AsNoTracking()
            .Where(c =>
                (c.Scope.Type == ScopeType.Country && countryIds.Contains(c.Scope.TargetId))
                || (c.Scope.Type == ScopeType.City && cityIds.Contains(c.Scope.TargetId))
                || (c.Scope.Type == ScopeType.Destination && destinationIds.Contains(c.Scope.TargetId)))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Add(EmergencyContact contact) => _context.Set<EmergencyContact>().Add(contact);

    private static List<string> TargetIds(IReadOnlyCollection<RuleScope> scopes, ScopeType type)
        => scopes.Where(s => s.Type == type).Select(s => s.TargetId).ToList();
}
