using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Commands.ApproveLeaveByManager;

/// <summary>
/// The manager's approval — moves the request from PendingManagerApproval
/// to PendingHrApproval. It does NOT touch the employee's balance; that
/// only happens once HR approves (see LeaveApprovedByHrEventHandler).
/// </summary>
public sealed record ApproveLeaveByManagerCommand(Guid LeaveRequestId, Guid ManagerId) : IRequest;
