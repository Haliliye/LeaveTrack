using LeaveTrack.Application.Common.Exceptions;
using LeaveTrack.Application.Common.Interfaces;
using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Commands.ApproveLeaveByManager;

public sealed class ApproveLeaveByManagerCommandHandler : IRequestHandler<ApproveLeaveByManagerCommand>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPublisher _publisher;

    public ApproveLeaveByManagerCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        IEmployeeRepository employeeRepository,
        IPublisher publisher)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _employeeRepository = employeeRepository;
        _publisher = publisher;
    }

    public async Task Handle(ApproveLeaveByManagerCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetByIdAsync(request.LeaveRequestId, cancellationToken)
            ?? throw new KeyNotFoundException($"Leave request '{request.LeaveRequestId}' not found.");

        var employee = await _employeeRepository.GetByIdAsync(leaveRequest.EmployeeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Employee '{leaveRequest.EmployeeId}' not found.");

        // Conflict-of-interest guard, defense in depth — the ManagerId
        // scope check below already rules this out in the normal case,
        // but nothing stops bad data from setting someone as their own
        // manager, so check explicitly too.
        if (leaveRequest.EmployeeId == request.ManagerId)
            throw new ForbiddenActionException("You cannot approve your own leave request.");

        // Scope check — without this, any Manager-role account could
        // approve any employee's request, not just their own reports'.
        if (employee.ManagerId != request.ManagerId)
            throw new ForbiddenActionException("You can only approve requests from your own reports.");

        // All we do here is ask the aggregate to transition itself — the
        // state-machine rule ("must be PendingManagerApproval") lives in
        // LeaveRequest.ApproveByManager, not in this handler.
        leaveRequest.ApproveByManager(request.ManagerId);

        await _leaveRequestRepository.UpdateAsync(leaveRequest, cancellationToken);

        foreach (var domainEvent in leaveRequest.DomainEvents)
            await _publisher.Publish(domainEvent, cancellationToken);

        leaveRequest.ClearDomainEvents();
    }
}
