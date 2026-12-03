using Microsoft.EntityFrameworkCore;
using Voyara.Domain.Entities.Notifications;
using Voyara.Domain.Enums;
using Voyara.Domain.Repositories.Notifications;
using Voyara.Infrastructure.Persistence;

namespace Voyara.Infrastructure.Persistence.Repositories.Notifications;

public sealed class NotificationPreferenceRepository : INotificationPreferenceRepository
{
    private readonly VoyaraDbContext _context;

    public NotificationPreferenceRepository(VoyaraDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<NotificationPreference>> GetByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Set<NotificationPreference>()
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    public Task<NotificationPreference?> GetAsync(
        Guid userId,
        NotificationType type,
        NotificationChannel channel,
        CancellationToken cancellationToken = default)
    {
        var id = NotificationPreference.ComputeId(userId, type, channel);
        return _context.Set<NotificationPreference>()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public void Add(NotificationPreference preference)
    {
        _context.Set<NotificationPreference>().Add(preference);
    }
}