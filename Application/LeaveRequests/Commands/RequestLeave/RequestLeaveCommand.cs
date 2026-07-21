using LeaveTrack.Domain.LeaveRequests;
using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Commands.RequestLeave;

/// <summary>
/// Command = intent to change state. Returns only the new id — commands
/// should not leak read-model shaped data back out; call a query afterwards
/// if the caller needs the full resource.
/// </summary>
public sealed record RequestLeaveCommand(
    Guid EmployeeId,
    DateOnly StartDate,
    DateOnly EndDate,
    LeaveType Type) : IRequest<Guid>;
