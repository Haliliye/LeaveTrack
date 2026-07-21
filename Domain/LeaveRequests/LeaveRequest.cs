using LeaveTrack.Domain.Common;
using LeaveTrack.Domain.Exceptions;
using LeaveTrack.Domain.LeaveRequests.Events;

namespace LeaveTrack.Domain.LeaveRequests;

/// <summary>
/// Aggregate root. Owns the approval state machine and enforces that
/// only valid transitions occur. This is the write-model consistency
/// boundary — nothing outside this class mutates Status directly.
/// </summary>
public sealed class LeaveRequest : AggregateRoot
{
    public Guid EmployeeId { get; private set; }
    public DateRange Period { get; private set; } = null!;
    public LeaveType Type { get; private set; }
    public LeaveRequestStatus Status { get; private set; }
    public Guid? ApprovingManagerId { get; private set; }
    public string? DecisionReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private LeaveRequest() { } // for persistence mapping

    private LeaveRequest(Guid id, Guid employeeId, DateRange period, LeaveType type, LeaveRequestStatus initialStatus)
        : base(id)
    {
        EmployeeId = employeeId;
        Period = period;
        Type = type;
        Status = initialStatus;
        CreatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Factory method — the only way to create a LeaveRequest. Validates
    /// invariants (balance, overlap) before the aggregate is allowed to exist.
    /// Balance/overlap checks against *other* aggregates are passed in already
    /// evaluated by the application layer / a domain service, since a single
    /// aggregate cannot query across aggregate boundaries.
    /// </summary>
    /// <param name="requesterHasManager">
    /// False for Manager/HR accounts with no manager of their own on file.
    /// Their request skips straight to PendingHrApproval — there's no one
    /// to sit in the Manager stage, so leaving it there would strand the
    /// request forever with nobody able to see or act on it.
    /// </param>
    public static LeaveRequest Create(
        Guid employeeId,
        DateRange period,
        LeaveType type,
        int availableBalanceDays,
        bool hasOverlappingRequest,
        bool requesterHasManager = true)
    {
        if (hasOverlappingRequest)
            throw new OverlappingLeaveRequestException();

        // Only Annual leave draws down the balance. Sick and Bereavement
        // are treated like Unpaid for balance purposes here — most
        // companies track those against separate (often uncapped)
        // policies rather than the annual allotment; a fuller model would
        // give each type its own pool (see M2/IMPROVEMENTS.md).
        if (type == LeaveType.Annual && period.TotalDays > availableBalanceDays)
            throw new InsufficientLeaveBalanceException(period.TotalDays, availableBalanceDays);

        var initialStatus = requesterHasManager
            ? LeaveRequestStatus.PendingManagerApproval
            : LeaveRequestStatus.PendingHrApproval;

        var request = new LeaveRequest(Guid.NewGuid(), employeeId, period, type, initialStatus);

        request.AddDomainEvent(new LeaveRequestedEvent(
            request.Id, employeeId, period.StartDate, period.EndDate,
            period.TotalDays, type, initialStatus, DateTime.UtcNow));

        return request;
    }

    public void ApproveByManager(Guid managerId)
    {
        EnsureStatus(LeaveRequestStatus.PendingManagerApproval, nameof(ApproveByManager));

        ApprovingManagerId = managerId;
        Status = LeaveRequestStatus.PendingHrApproval;

        AddDomainEvent(new LeaveApprovedByManagerEvent(Id, managerId, DateTime.UtcNow));
    }

    public void ApproveByHr(Guid hrUserId)
    {
        EnsureStatus(LeaveRequestStatus.PendingHrApproval, nameof(ApproveByHr));

        Status = LeaveRequestStatus.Approved;

        AddDomainEvent(new LeaveApprovedByHrEvent(Id, hrUserId, DateTime.UtcNow));
    }

    public void Reject(Guid rejectedByUserId, string reason)
    {
        if (Status is LeaveRequestStatus.Approved or LeaveRequestStatus.Rejected or LeaveRequestStatus.Cancelled)
            throw new InvalidLeaveStatusTransitionException(Status.ToString(), LeaveRequestStatus.Rejected.ToString());

        Status = LeaveRequestStatus.Rejected;
        DecisionReason = reason;

        AddDomainEvent(new LeaveRejectedEvent(Id, rejectedByUserId, reason, DateTime.UtcNow));
    }

    public void Cancel()
    {
        if (Status is LeaveRequestStatus.Rejected or LeaveRequestStatus.Cancelled)
            throw new InvalidLeaveStatusTransitionException(Status.ToString(), LeaveRequestStatus.Cancelled.ToString());

        // Once approved leave has actually started, cancelling it here
        // would silently restore balance for days already taken — that
        // needs a different, deliberate process (e.g. HR manually
        // correcting the record), not a one-click self-service cancel.
        if (Status == LeaveRequestStatus.Approved && Period.StartDate <= DateOnly.FromDateTime(DateTime.UtcNow))
            throw new DomainException("Cannot cancel a leave that has already started.");

        // Only Approved Annual leave ever actually deducted anything (see
        // Create's balance check and LeaveApprovedByHrEventHandler) — a
        // cancelled Sick/Bereavement/Unpaid request has nothing to restore,
        // even if it reached Approved.
        var balanceWasDeducted = Status == LeaveRequestStatus.Approved && Type == LeaveType.Annual;
        Status = LeaveRequestStatus.Cancelled;

        AddDomainEvent(new LeaveCancelledEvent(Id, EmployeeId, Period.TotalDays, balanceWasDeducted, DateTime.UtcNow));
    }

    private void EnsureStatus(LeaveRequestStatus expected, string operation)
    {
        if (Status != expected)
            throw new InvalidLeaveStatusTransitionException(Status.ToString(), expected.ToString());
    }
}
