using Chikado.Application.Notifications.Contracts;

namespace Chikado.Application.Notifications.Interfaces;

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(Guid recipientUserId, CancellationToken cancellationToken = default);
    Task<bool> MarkAsReadAsync(Guid recipientUserId, Guid notificationId, CancellationToken cancellationToken = default);
    Task<bool> MuteReminderAsync(Guid recipientUserId, Guid notificationId, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, NotificationDto? Notification)> RespondToReservationFollowUpAsync(
        Guid recipientUserId,
        Guid notificationId,
        string answer,
        CancellationToken cancellationToken = default);
    Task MarkAllAsReadAsync(Guid recipientUserId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid recipientUserId, Guid notificationId, CancellationToken cancellationToken = default);
    Task ClearAllAsync(Guid recipientUserId, CancellationToken cancellationToken = default);
}
