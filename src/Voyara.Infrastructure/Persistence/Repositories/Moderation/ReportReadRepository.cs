using Microsoft.EntityFrameworkCore;
using Voyara.Application.DTOs;
using Voyara.Application.Moderation;
using Voyara.Application.Moderation.DTOs;

namespace Voyara.Infrastructure.Persistence.Repositories.Moderation;

/// <summary>EF Core implementation of the filtered, paged report listing used by the moderation queue.</summary>
public sealed class ReportReadRepository : IReportReadRepository
{
    private readonly VoyaraDbContext _context;

    /// <summary>Creates the repository.</summary>
    public ReportReadRepository(VoyaraDbContext context) => _context = context;

    /// <inheritdoc />
    public async Task<PagedResult<ReportResponse>> SearchAsync(
        ReportSearchCriteria criteria,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Reports.AsNoTracking().AsQueryable();

        if (criteria.Status is { } status)
        {
            query = query.Where(report => report.Status == status);
        }

        if (criteria.TargetType is { } targetType)
        {
            query = query.Where(report => report.Target.Type == targetType);
        }

        if (criteria.TargetId is { } targetId)
        {
            query = query.Where(report => report.Target.Id == targetId);
        }

        if (criteria.ReporterId is { } reporterId)
        {
            query = query.Where(report => report.ReporterId == reporterId);
        }

        if (criteria.ActionTaken is { } actionTaken)
        {
            query = query.Where(report => report.ActionTaken == actionTaken);
        }

        if (criteria.ResolvedBy is { } resolvedBy)
        {
            query = query.Where(report => report.ResolvedBy == resolvedBy);
        }

        if (!string.IsNullOrEmpty(criteria.Reason))
        {
            var reason = criteria.Reason;
            query = query.Where(report => report.Reason.Contains(reason));
        }

        if (criteria.CreatedFrom is { } createdFrom)
        {
            query = query.Where(report => report.CreatedAt >= createdFrom);
        }

        if (criteria.CreatedTo is { } createdTo)
        {
            query = query.Where(report => report.CreatedAt <= createdTo);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var ordered = criteria.OldestFirst
            ? query.OrderBy(report => report.CreatedAt).ThenBy(report => report.Id)
            : query.OrderByDescending(report => report.CreatedAt).ThenByDescending(report => report.Id);

        var reports = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ReportResponse>(
            reports.Select(ReportResponse.FromEntity).ToList(),
            totalCount,
            page,
            pageSize);
    }
}
