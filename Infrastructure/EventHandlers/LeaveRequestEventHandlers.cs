using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Domain.Employees;
using LeaveTrack.Domain.LeaveRequests.Events;
using LeaveTrack.Infrastructure.Persistence;
using LeaveTrack.Infrastructure.Persistence.ReadModels;
using MediatR;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace LeaveTrack.Infrastructure.EventHandlers;

/// <summary>
/// When a leave is requested: insert a row into the denormalized
/// "pending_approvals_view" so the manager's dashboard is a single-document
/// read. This is the projection step of CQRS — the write model (LeaveRequest)
/// knows nothing about this collection's existence.
/// </summary>
public sealed class LeaveRequestedEventHandler : INotificationHandler<LeaveRequestedEvent>
{
    private readonly MongoDbContext _context;
    private readonly IEmployeeRepository _employeeRepository;

    public LeaveRequestedEventHandler(MongoDbContext context, IEmployeeRepository employeeRepository)
    {
        _context = context;
        _employeeRepository = employeeRepository;
    }

    public async Task Handle(LeaveRequestedEvent notification, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(notification.EmployeeId, cancellationToken);
        if (employee is null) return; // defensive: shouldn't happen, write side already validated

        // Usually "Manager" — but a requester with no manager on file
        // (e.g. a Manager or HR account taking their own leave) starts
        // straight at "HR" instead, per LeaveRequest.Create.
        var initialStage = notification.InitialStatus == Domain.LeaveRequests.LeaveRequestStatus.PendingHrApproval
            ? "HR"
            : "Manager";

        var readModel = new PendingApprovalReadModel
        {
            LeaveRequestId = notification.LeaveRequestId,
            EmployeeId = notification.EmployeeId,
            EmployeeName = employee.FullName,
            Department = employee.Department,
            StartDate = notification.StartDate,
            EndDate = notification.EndDate,
            TotalDays = notification.TotalDays,
            LeaveType = notification.Type.ToString(),
            PendingStage = initialStage,
            ManagerId = employee.ManagerId,
            RequestedAtUtc = notification.OccurredOnUtc
        };

        await _context.PendingApprovalsView.InsertOneAsync(readModel, cancellationToken: cancellationToken);
    }
}

/// <summary>When a manager approves, the row moves from "Manager" stage to "HR" stage.</summary>
public sealed class LeaveApprovedByManagerEventHandler : INotificationHandler<LeaveApprovedByManagerEvent>
{
    private readonly MongoDbContext _context;

    public LeaveApprovedByManagerEventHandler(MongoDbContext context) => _context = context;

    public Task Handle(LeaveApprovedByManagerEvent notification, CancellationToken cancellationToken)
    {
        var filter = Builders<PendingApprovalReadModel>.Filter.Eq(x => x.LeaveRequestId, notification.LeaveRequestId);
        var update = Builders<PendingApprovalReadModel>.Update.Set(x => x.PendingStage, "HR");
        return _context.PendingApprovalsView.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
    }
}

/// <summary>
/// When HR approves: remove from the pending view (nothing left to approve)
/// and deduct the employee's balance. Balance mutation happens here, on the
/// Employee aggregate, rather than inside LeaveRequest — a single aggregate
/// cannot reach across to mutate another aggregate directly.
/// </summary>
public sealed class LeaveApprovedByHrEventHandler : INotificationHandler<LeaveApprovedByHrEvent>
{
    private readonly MongoDbContext _context;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly ILogger<LeaveApprovedByHrEventHandler> _logger;

    public LeaveApprovedByHrEventHandler(
        MongoDbContext context,
        IEmployeeRepository employeeRepository,
        ILeaveRequestRepository leaveRequestRepository,
        ILogger<LeaveApprovedByHrEventHandler> logger)
    {
        _context = context;
        _employeeRepository = employeeRepository;
        _leaveRequestRepository = leaveRequestRepository;
        _logger = logger;
    }

    public async Task Handle(LeaveApprovedByHrEvent notification, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetByIdAsync(notification.LeaveRequestId, cancellationToken);
        if (leaveRequest is null) return;

        // Read-model cleanup runs FIRST and unconditionally. The write
        // side (LeaveRequest.Status = Approved) already committed
        // successfully before this handler even started — if the balance
        // update below fails for any reason, the request must still
        // disappear from the pending queue, or it becomes a stuck
        // "ghost" row that a user can click Approve on again, only to
        // get a confusing "already Approved" error (H7's accepted
        // eventual-consistency tradeoff: we favor a consistent UI over a
        // guaranteed-atomic balance deduction).
        var filter = Builders<PendingApprovalReadModel>.Filter.Eq(x => x.LeaveRequestId, notification.LeaveRequestId);
        await _context.PendingApprovalsView.DeleteOneAsync(filter, cancellationToken);

        if (leaveRequest.Type != Domain.LeaveRequests.LeaveType.Annual)
            return;

        try
        {
            var employee = await _employeeRepository.GetByIdAsync(leaveRequest.EmployeeId, cancellationToken);
            if (employee is null) return;

            employee.DeductBalance(leaveRequest.Period.TotalDays);
            await _employeeRepository.UpdateAsync(employee, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to deduct balance for employee {EmployeeId} after leave request {LeaveRequestId} " +
                "was HR-approved. The request is still marked Approved and no longer shows in the queue, " +
                "but the balance may need manual correction.",
                leaveRequest.EmployeeId, leaveRequest.Id);
        }
    }
}

/// <summary>Rejection also clears the pending-approvals row.</summary>
public sealed class LeaveRejectedEventHandler : INotificationHandler<LeaveRejectedEvent>
{
    private readonly MongoDbContext _context;

    public LeaveRejectedEventHandler(MongoDbContext context) => _context = context;

    public Task Handle(LeaveRejectedEvent notification, CancellationToken cancellationToken)
    {
        var filter = Builders<PendingApprovalReadModel>.Filter.Eq(x => x.LeaveRequestId, notification.LeaveRequestId);
        return _context.PendingApprovalsView.DeleteOneAsync(filter, cancellationToken);
    }
}

/// <summary>
/// Cancellation clears any pending-approvals row (harmless no-op if it was
/// already gone), and — only if the request had already been HR-approved,
/// meaning the balance was actually deducted — restores those days.
/// </summary>
public sealed class LeaveCancelledEventHandler : INotificationHandler<LeaveCancelledEvent>
{
    private readonly MongoDbContext _context;
    private readonly IEmployeeRepository _employeeRepository;

    public LeaveCancelledEventHandler(MongoDbContext context, IEmployeeRepository employeeRepository)
    {
        _context = context;
        _employeeRepository = employeeRepository;
    }

    public async Task Handle(LeaveCancelledEvent notification, CancellationToken cancellationToken)
    {
        var filter = Builders<PendingApprovalReadModel>.Filter.Eq(x => x.LeaveRequestId, notification.LeaveRequestId);
        await _context.PendingApprovalsView.DeleteOneAsync(filter, cancellationToken);

        if (!notification.BalanceWasDeducted) return;

        var employee = await _employeeRepository.GetByIdAsync(notification.EmployeeId, cancellationToken);
        if (employee is null) return;

        employee.RestoreBalance(notification.TotalDays);
        await _employeeRepository.UpdateAsync(employee, cancellationToken);
    }
}
