using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Notifications;
using Voyara.Domain.Repositories.Notifications;
using Voyara.Infrastructure.Persistence;

namespace Voyara.Infrastructure.Persistence.Repositories.Notifications;

public sealed class NotificationRepository : INotificationRepository
{
    private readonly VoyaraDbContext _context;

    public NotificationRepository(VoyaraDbContext context)
    {
        _context = context;
    }

    public Task<Notification?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _context.Set<Notification>()
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
    }

    public async Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetPagedByUserAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        bool? isRead = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Set<Notification>()
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        if (isRead.HasValue)
        {
            query = query.Where(n => n.IsRead == isRead.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip(pageNumber * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<Notification>> GetUnreadByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Set<Notification>()
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(cancellationToken);
    }

    public Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.Set<Notification>()
            .CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);
    }

    public void Add(Notification notification)
    {
        _context.Set<Notification>().Add(notification);
    }
}