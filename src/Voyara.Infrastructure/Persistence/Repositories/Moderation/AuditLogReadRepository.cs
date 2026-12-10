using Microsoft.EntityFrameworkCore;
using Voyara.Application.DTOs;
using Voyara.Application.Moderation;
using Voyara.Application.Moderation.DTOs;

namespace Voyara.Infrastructure.Persistence.Repositories.Moderation;

/// <summary>EF Core implementation of the filtered, paged audit log listing.</summary>
public sealed class AuditLogReadRepository : IAuditLogReadRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the repository.</summary>
    public AuditLogReadRepository(VoyaraDbContext context) => _context = context;

    /// <inheritdoc />
    public async Task<PagedResult<AuditLogResponse>> SearchAsync(
        AuditLogSearchCriteria criteria,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs.AsNoTracking().AsQueryable();

        if (criteria.ActorId is { } actorId)
        {
            query = query.Where(log => log.ActorId == actorId);
        }

        if (criteria.TargetType is { } targetType)
        {
            query = query.Where(log => log.TargetType == targetType);
        }

        if (criteria.TargetId is { } targetId)
        {
            query = query.Where(log => log.TargetId == targetId);
        }

        if (criteria.Action is { } action)
        {
            query = query.Where(log => log.Action == action);
        }

        if (criteria.From is { } from)
        {
            query = query.Where(log => log.Timestamp >= from);
        }

        if (criteria.To is { } to)
        {
            query = query.Where(log => log.Timestamp <= to);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var logs = await query
            .OrderByDescending(log => log.Timestamp)
            .ThenByDescending(log => log.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLogResponse>(
            logs.Select(AuditLogResponse.FromEntity).ToList(),
            totalCount,
            page,
            pageSize);
    }
}
