using LeaveTrack.Domain.LeaveRequests.Events;
using LeaveTrack.Infrastructure.Persistence;
using LeaveTrack.Infrastructure.Persistence.ReadModels;
using MediatR;

namespace LeaveTrack.Infrastructure.EventHandlers;

/// <summary>
/// One handler class per event, all writing to the same append-only
/// "audit_log" collection. Kept separate from the pending-approvals /
/// balance handlers above — this one has no business logic, it just
/// records what happened, when, and by whom (M7).
/// </summary>
public sealed class AuditLogEventHandlers :
    INotificationHandler<LeaveRequestedEvent>,
    INotificationHandler<LeaveApprovedByManagerEvent>,
    INotificationHandler<LeaveApprovedByHrEvent>,
    INotificationHandler<LeaveRejectedEvent>,
    INotificationHandler<LeaveCancelledEvent>
{
    private readonly MongoDbContext _context;

    public AuditLogEventHandlers(MongoDbContext context)
    {
        _context = context;
    }

    private Task Append(Guid leaveRequestId, string eventType, Guid? actorId, string details, DateTime occurredAtUtc, CancellationToken ct)
        => _context.AuditLog.InsertOneAsync(new AuditLogEntry
        {
            LeaveRequestId = leaveRequestId,
            EventType = eventType,
            ActorId = actorId,
            Details = details,
            OccurredAtUtc = occurredAtUtc
        }, cancellationToken: ct);

    public Task Handle(LeaveRequestedEvent notification, CancellationToken cancellationToken) =>
        Append(notification.LeaveRequestId, "Requested", notification.EmployeeId,
            $"{notification.TotalDays} day(s) of {notification.Type}, {notification.StartDate}–{notification.EndDate}",
            notification.OccurredOnUtc, cancellationToken);

    public Task Handle(LeaveApprovedByManagerEvent notification, CancellationToken cancellationToken) =>
        Append(notification.LeaveRequestId, "ApprovedByManager", notification.ManagerId, "",
            notification.OccurredOnUtc, cancellationToken);

    public Task Handle(LeaveApprovedByHrEvent notification, CancellationToken cancellationToken) =>
        Append(notification.LeaveRequestId, "ApprovedByHr", notification.HrUserId, "",
            notification.OccurredOnUtc, cancellationToken);

    public Task Handle(LeaveRejectedEvent notification, CancellationToken cancellationToken) =>
        Append(notification.LeaveRequestId, "Rejected", notification.RejectedByUserId, notification.Reason,
            notification.OccurredOnUtc, cancellationToken);

    public Task Handle(LeaveCancelledEvent notification, CancellationToken cancellationToken) =>
        Append(notification.LeaveRequestId, "Cancelled", notification.EmployeeId,
            notification.BalanceWasDeducted ? "balance restored" : "",
            notification.OccurredOnUtc, cancellationToken);
}
