using LeaveTrack.Application.Common.Exceptions;
using LeaveTrack.Application.Common.Interfaces;
using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Commands.ApproveLeaveByHr;

public sealed class ApproveLeaveByHrCommandHandler : IRequestHandler<ApproveLeaveByHrCommand>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IPublisher _publisher;

    public ApproveLeaveByHrCommandHandler(
        ILeaveRequestRepository leaveRequestRepository, IPublisher publisher)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _publisher = publisher;
    }

    public async Task Handle(ApproveLeaveByHrCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetByIdAsync(request.LeaveRequestId, cancellationToken)
            ?? throw new KeyNotFoundException($"Leave request '{request.LeaveRequestId}' not found.");

        // Conflict-of-interest guard: an HR account's own request can reach
        // this stage (manager-less requesters skip straight to HR), but
        // that HR user shouldn't be the one who signs off on it.
        if (leaveRequest.EmployeeId == request.HrUserId)
            throw new ForbiddenActionException("You cannot approve your own leave request.");

        leaveRequest.ApproveByHr(request.HrUserId);

        await _leaveRequestRepository.UpdateAsync(leaveRequest, cancellationToken);

        // Publishing LeaveApprovedByHrEvent here is what triggers the
        // balance deduction and removes the row from pending_approvals_view
        // — see LeaveApprovedByHrEventHandler in Infrastructure.
        foreach (var domainEvent in leaveRequest.DomainEvents)
            await _publisher.Publish(domainEvent, cancellationToken);

        leaveRequest.ClearDomainEvents();
    }
}
