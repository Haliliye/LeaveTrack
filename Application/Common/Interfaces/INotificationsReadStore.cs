using LeaveTrack.Application.Notifications.Queries.GetMyNotifications;

namespace LeaveTrack.Application.Common.Interfaces;

public interface INotificationsReadStore
{
    Task<List<NotificationDto>> GetForRecipientAsync(Guid recipientEmployeeId, CancellationToken ct = default);
    Task MarkReadAsync(Guid notificationId, Guid recipientEmployeeId, CancellationToken ct = default);
}
