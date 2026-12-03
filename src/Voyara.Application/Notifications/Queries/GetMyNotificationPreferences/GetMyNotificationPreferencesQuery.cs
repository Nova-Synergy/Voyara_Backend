using Voyara.Application.Abstractions.Messaging;
using Voyara.Application.DTOs;

namespace Voyara.Application.Notifications.Queries.GetMyNotificationPreferences;

public sealed record GetMyNotificationPreferencesQuery()
    : IQuery<IReadOnlyList<NotificationPreferenceResponse>>;