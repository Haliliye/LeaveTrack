using LeaveTrack.Application.Common.Exceptions;
using LeaveTrack.Application.Common.Interfaces;
using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Commands.CancelLeaveRequest;

public sealed class CancelLeaveRequestCommandHandler : IRequestHandler<CancelLeaveRequestCommand>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IPublisher _publisher;

    public CancelLeaveRequestCommandHandler(
        ILeaveRequestRepository leaveRequestRepository, IPublisher publisher)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _publisher = publisher;
    }

    public async Task Handle(CancelLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetByIdAsync(request.LeaveRequestId, cancellationToken)
            ?? throw new KeyNotFoundException($"Leave request '{request.LeaveRequestId}' not found.");

        // Ownership check — without this, any authenticated user could
        // cancel anyone else's request (including restoring balance on an
        // approved one that isn't theirs).
        if (leaveRequest.EmployeeId != request.CallerId)
            throw new ForbiddenActionException("You can only cancel your own leave requests.");

        leaveRequest.Cancel();

        await _leaveRequestRepository.UpdateAsync(leaveRequest, cancellationToken);

        foreach (var domainEvent in leaveRequest.DomainEvents)
            await _publisher.Publish(domainEvent, cancellationToken);

        leaveRequest.ClearDomainEvents();
    }
}
