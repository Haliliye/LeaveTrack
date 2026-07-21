using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Commands.CancelLeaveRequest;

/// <summary>
/// The employee cancels their own request. If it was already Approved,
/// LeaveCancelledEventHandler restores the deducted balance days.
/// </summary>
public sealed record CancelLeaveRequestCommand(Guid LeaveRequestId, Guid CallerId) : IRequest;
