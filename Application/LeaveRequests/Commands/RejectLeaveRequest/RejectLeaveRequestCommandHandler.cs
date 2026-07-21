using LeaveTrack.Application.Common.Exceptions;
using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Domain.LeaveRequests;
using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Commands.RejectLeaveRequest;

public sealed class RejectLeaveRequestCommandHandler : IRequestHandler<RejectLeaveRequestCommand>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPublisher _publisher;

    public RejectLeaveRequestCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        IEmployeeRepository employeeRepository,
        IPublisher publisher)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _employeeRepository = employeeRepository;
        _publisher = publisher;
    }

    public async Task Handle(RejectLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetByIdAsync(request.LeaveRequestId, cancellationToken)
            ?? throw new KeyNotFoundException($"Leave request '{request.LeaveRequestId}' not found.");

        // Which check applies depends on which stage the request is
        // currently sitting in — a Manager can only reject while it's
        // still awaiting THEIR approval; HR only once it reaches them.
        // (LeaveRequest.Reject itself still rejects the terminal-state
        // cases like already-Approved/Rejected/Cancelled.)
        if (leaveRequest.Status == LeaveRequestStatus.PendingManagerApproval)
        {
            if (request.CallerRole != "Manager")
                throw new ForbiddenActionException("Only the assigned manager can reject at this stage.");

            var employee = await _employeeRepository.GetByIdAsync(leaveRequest.EmployeeId, cancellationToken)
                ?? throw new KeyNotFoundException($"Employee '{leaveRequest.EmployeeId}' not found.");

            if (employee.ManagerId != request.CallerId)
                throw new ForbiddenActionException("You can only reject requests from your own reports.");
        }
        else if (leaveRequest.Status == LeaveRequestStatus.PendingHrApproval)
        {
            if (request.CallerRole != "Hr")
                throw new ForbiddenActionException("Only HR can reject at this stage.");
        }

        leaveRequest.Reject(request.CallerId, request.Reason);

        await _leaveRequestRepository.UpdateAsync(leaveRequest, cancellationToken);

        foreach (var domainEvent in leaveRequest.DomainEvents)
            await _publisher.Publish(domainEvent, cancellationToken);

        leaveRequest.ClearDomainEvents();
    }
}
