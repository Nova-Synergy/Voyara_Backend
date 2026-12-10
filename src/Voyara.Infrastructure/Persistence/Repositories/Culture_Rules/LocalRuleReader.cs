using Microsoft.EntityFrameworkCore;
using Voyara.Application.CultureRules;
using Voyara.Domain.Entities.Culture_Rules;

namespace Voyara.Infrastructure.Persistence.Repositories.Culture_Rules;

/// <summary>EF Core implementation of <see cref="ILocalRuleReader"/>.</summary>
public sealed class LocalRuleReader : ILocalRuleReader
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the reader.</summary>
    public LocalRuleReader(VoyaraDbContext context) => _context = context;

    /// <inheritdoc />
    public async Task<(IReadOnlyList<LocalRule> Items, int TotalCount)> ListAsync(
        LocalRuleFilter filter, CancellationToken cancellationToken = default)
    {
        var types = filter.Types.ToList();
        var query = _context.LocalRules.AsNoTracking().Where(r => types.Contains(r.Type));

        if (filter.ScopeType is { } scopeType && !string.IsNullOrEmpty(filter.ScopeId))
        {
            var scopeId = filter.ScopeId;
            query = query.Where(r => r.Scope.Type == scopeType && r.Scope.TargetId == scopeId);
        }

        if (filter.IsOfficial is { } isOfficial)
        {
            query = query.Where(r => r.IsOfficial == isOfficial);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(r => r.Type)
            .ThenBy(r => r.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
