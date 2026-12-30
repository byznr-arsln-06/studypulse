using StudyPulse.Application.Modules.Notifications.DTOs;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Notifications.Interfaces;

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> GetMyNotificationsAsync(Guid userId, bool unreadOnly = false, CancellationToken cancellationToken = default);
    Task CreateNotificationAsync(Guid userId, NotificationType type, string title, string message, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default);
    Task MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default);
}
