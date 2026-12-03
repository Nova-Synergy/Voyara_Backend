using Voyara.Domain.Enums;

namespace Voyara.Application.DTOs;

public sealed record NotificationResponse(
    Guid Id,
    NotificationType Type,
    string Title,
    string Body,
    NotificationChannel Channel,
    bool IsRead,
    string? Payload,
    DateTimeOffset CreatedAt);

public sealed record NotificationPreferenceResponse(
    Guid Id,
    NotificationType Type,
    NotificationChannel Channel,
    bool IsEnabled);