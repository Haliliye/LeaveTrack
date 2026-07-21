using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Application.Notifications.Queries.GetMyNotifications;
using LeaveTrack.Infrastructure.Persistence.ReadModels;
using MongoDB.Driver;

namespace LeaveTrack.Infrastructure.Persistence.Repositories;

public sealed class NotificationsReadStore : INotificationsReadStore
{
    private readonly MongoDbContext _context;

    public NotificationsReadStore(MongoDbContext context)
    {
        _context = context;
    }

    public async Task<List<NotificationDto>> GetForRecipientAsync(Guid recipientEmployeeId, CancellationToken ct = default)
    {
        var entries = await _context.Notifications
            .Find(x => x.RecipientEmployeeId == recipientEmployeeId)
            .SortByDescending(x => x.CreatedAtUtc)
            .Limit(50)
            .ToListAsync(ct);

        return entries.Select(e => new NotificationDto(e.Id, e.Message, e.CreatedAtUtc, e.Read)).ToList();
    }

    public Task MarkReadAsync(Guid notificationId, Guid recipientEmployeeId, CancellationToken ct = default)
    {
        // Scoped by recipient too — a notification id alone shouldn't let
        // one user mark someone else's notification as read.
        var filter = Builders<NotificationEntry>.Filter.And(
            Builders<NotificationEntry>.Filter.Eq(x => x.Id, notificationId),
            Builders<NotificationEntry>.Filter.Eq(x => x.RecipientEmployeeId, recipientEmployeeId));
        var update = Builders<NotificationEntry>.Update.Set(x => x.Read, true);
        return _context.Notifications.UpdateOneAsync(filter, update, cancellationToken: ct);
    }
}
