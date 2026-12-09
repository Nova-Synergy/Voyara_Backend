using Voyara.Domain.Entities.Notifications;
using Voyara.Domain.Enums;

namespace Voyara.Domain.Repositories.Notifications;

public interface INotificationPreferenceRepository
{
    Task<IReadOnlyList<NotificationPreference>> GetByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<NotificationPreference?> GetAsync(
        Guid userId,
        NotificationType type,
        NotificationChannel channel,
        CancellationToken cancellationToken = default);

    void Add(NotificationPreference preference);
}