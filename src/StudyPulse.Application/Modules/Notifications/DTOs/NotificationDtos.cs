using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Notifications.DTOs;

public sealed record NotificationDto(
    Guid Id,
    NotificationType Type,
    string Title,
    string Message,
    bool IsRead,
    DateTime CreatedAtUtc);
