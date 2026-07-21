using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Commands.RejectLeaveRequest;

/// <summary>Either the manager or HR can reject, at whichever stage the request is pending —
/// but only the specific manager assigned to the employee, or any HR user, respectively.</summary>
public sealed record RejectLeaveRequestCommand(
    Guid LeaveRequestId, Guid CallerId, string CallerRole, string Reason) : IRequest;
