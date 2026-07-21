using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Commands.ApproveLeaveByHr;

/// <summary>
/// Final approval step — moves PendingHrApproval to Approved. The
/// LeaveApprovedByHrEvent handler (Infrastructure) is what actually
/// deducts the employee's balance, not this handler.
/// </summary>
public sealed record ApproveLeaveByHrCommand(Guid LeaveRequestId, Guid HrUserId) : IRequest;
