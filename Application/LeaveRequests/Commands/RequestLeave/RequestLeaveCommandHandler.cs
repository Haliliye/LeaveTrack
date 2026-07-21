using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Domain.LeaveRequests;
using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Commands.RequestLeave;

/// <summary>
/// Orchestrates the use case:
///  1. Load state needed to evaluate invariants (balance, overlap)
///  2. Ask the aggregate to create/mutate itself (all business rules live there)
///  3. Persist
///  4. Publish the domain events raised by the aggregate, so read-model
///     handlers (Infrastructure/EventHandlers) can update denormalized views.
/// The handler itself contains no business rules — it is pure coordination.
/// </summary>
public sealed class RequestLeaveCommandHandler : IRequestHandler<RequestLeaveCommand, Guid>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPublisher _publisher;

    public RequestLeaveCommandHandler(
        ILeaveRequestRepository leaveRequestRepository,
        IEmployeeRepository employeeRepository,
        IPublisher publisher)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _employeeRepository = employeeRepository;
        _publisher = publisher;
    }

    public async Task<Guid> Handle(RequestLeaveCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Employee '{request.EmployeeId}' not found.");

        var period = DateRange.Create(request.StartDate, request.EndDate);

        var hasOverlap = await _leaveRequestRepository.HasOverlappingRequestAsync(
            request.EmployeeId, request.StartDate, request.EndDate, cancellationToken);

        // All invariant checks (balance sufficiency, overlap) are enforced
        // inside the factory method — this call either succeeds or throws.
        // requesterHasManager: false for a Manager/HR account with no
        // manager of their own on file — their request starts straight
        // at HR instead of getting stranded with nobody to review it.
        var leaveRequest = Domain.LeaveRequests.LeaveRequest.Create(
            employee.Id, period, request.Type, employee.Balance.RemainingDays, hasOverlap,
            requesterHasManager: employee.ManagerId.HasValue);

        await _leaveRequestRepository.AddAsync(leaveRequest, cancellationToken);

        foreach (var domainEvent in leaveRequest.DomainEvents)
            await _publisher.Publish(domainEvent, cancellationToken);

        leaveRequest.ClearDomainEvents();

        return leaveRequest.Id;
    }
}
