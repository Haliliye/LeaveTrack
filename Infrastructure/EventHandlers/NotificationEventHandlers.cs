using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Domain.Employees;
using LeaveTrack.Domain.LeaveRequests;
using LeaveTrack.Domain.LeaveRequests.Events;
using LeaveTrack.Infrastructure.Persistence;
using LeaveTrack.Infrastructure.Persistence.ReadModels;
using MediatR;

namespace LeaveTrack.Infrastructure.EventHandlers;

/// <summary>
/// In-app notifications (M6) — each handler figures out who should hear
/// about the event and drops a row in the "notifications" collection.
/// Best-effort: a missing employee lookup just skips silently rather
/// than failing the whole event pipeline over a non-critical side effect.
/// </summary>
public sealed class NotificationEventHandlers :
    INotificationHandler<LeaveRequestedEvent>,
    INotificationHandler<LeaveApprovedByManagerEvent>,
    INotificationHandler<LeaveApprovedByHrEvent>,
    INotificationHandler<LeaveRejectedEvent>
{
    private readonly MongoDbContext _context;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ILeaveRequestRepository _leaveRequestRepository;

    public NotificationEventHandlers(
        MongoDbContext context, IEmployeeRepository employeeRepository, ILeaveRequestRepository leaveRequestRepository)
    {
        _context = context;
        _employeeRepository = employeeRepository;
        _leaveRequestRepository = leaveRequestRepository;
    }

    private Task Notify(Guid recipientEmployeeId, string message, CancellationToken ct) =>
        _context.Notifications.InsertOneAsync(new NotificationEntry
        {
            Id = Guid.NewGuid(),
            RecipientEmployeeId = recipientEmployeeId,
            Message = message,
            CreatedAtUtc = DateTime.UtcNow,
            Read = false
        }, cancellationToken: ct);

    private async Task NotifyAllHr(string message, CancellationToken ct)
    {
        var hrUsers = await _employeeRepository.GetByRoleAsync(EmployeeRole.Hr, ct);
        foreach (var hrUser in hrUsers)
            await Notify(hrUser.Id, message, ct);
    }

    public async Task Handle(LeaveRequestedEvent notification, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(notification.EmployeeId, cancellationToken);
        if (employee is null) return;

        if (notification.InitialStatus == LeaveRequestStatus.PendingManagerApproval && employee.ManagerId is Guid managerId)
        {
            await Notify(managerId, $"{employee.FullName} requested {notification.TotalDays} day(s) off — awaiting your approval.", cancellationToken);
        }
        else
        {
            await NotifyAllHr($"{employee.FullName} requested {notification.TotalDays} day(s) off — awaiting HR approval.", cancellationToken);
        }
    }

    public async Task Handle(LeaveApprovedByManagerEvent notification, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetByIdAsync(notification.LeaveRequestId, cancellationToken);
        if (leaveRequest is null) return;

        await Notify(leaveRequest.EmployeeId, "Your leave request was approved by your manager — now awaiting HR.", cancellationToken);
        await NotifyAllHr("A leave request is now awaiting HR approval.", cancellationToken);
    }

    public async Task Handle(LeaveApprovedByHrEvent notification, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetByIdAsync(notification.LeaveRequestId, cancellationToken);
        if (leaveRequest is null) return;

        await Notify(leaveRequest.EmployeeId, "Your leave request was approved!", cancellationToken);
    }

    public async Task Handle(LeaveRejectedEvent notification, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetByIdAsync(notification.LeaveRequestId, cancellationToken);
        if (leaveRequest is null) return;

        await Notify(leaveRequest.EmployeeId, $"Your leave request was rejected: {notification.Reason}", cancellationToken);
    }
}
