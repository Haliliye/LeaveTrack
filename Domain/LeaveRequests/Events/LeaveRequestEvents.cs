using LeaveTrack.Domain.Common;

namespace LeaveTrack.Domain.LeaveRequests.Events;

public sealed record LeaveRequestedEvent(
    Guid LeaveRequestId,
    Guid EmployeeId,
    DateOnly StartDate,
    DateOnly EndDate,
    int TotalDays,
    LeaveType Type,
    LeaveRequestStatus InitialStatus,
    DateTime OccurredOnUtc) : IDomainEvent;

public sealed record LeaveApprovedByManagerEvent(
    Guid LeaveRequestId,
    Guid ManagerId,
    DateTime OccurredOnUtc) : IDomainEvent;

public sealed record LeaveApprovedByHrEvent(
    Guid LeaveRequestId,
    Guid HrUserId,
    DateTime OccurredOnUtc) : IDomainEvent;

public sealed record LeaveRejectedEvent(
    Guid LeaveRequestId,
    Guid RejectedByUserId,
    string Reason,
    DateTime OccurredOnUtc) : IDomainEvent;

public sealed record LeaveCancelledEvent(
    Guid LeaveRequestId,
    Guid EmployeeId,
    int TotalDays,
    bool BalanceWasDeducted,
    DateTime OccurredOnUtc) : IDomainEvent;
