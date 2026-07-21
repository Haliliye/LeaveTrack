using LeaveTrack.Application.Common.Exceptions;
using LeaveTrack.Application.Common.Interfaces;
using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Queries.GetLeaveRequestAudit;

public sealed class GetLeaveRequestAuditQueryHandler
    : IRequestHandler<GetLeaveRequestAuditQuery, List<AuditEntryDto>>
{
    private readonly IAuditLogReadStore _auditLogReadStore;
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IEmployeeRepository _employeeRepository;

    public GetLeaveRequestAuditQueryHandler(
        IAuditLogReadStore auditLogReadStore,
        ILeaveRequestRepository leaveRequestRepository,
        IEmployeeRepository employeeRepository)
    {
        _auditLogReadStore = auditLogReadStore;
        _leaveRequestRepository = leaveRequestRepository;
        _employeeRepository = employeeRepository;
    }

    public async Task<List<AuditEntryDto>> Handle(GetLeaveRequestAuditQuery request, CancellationToken cancellationToken)
    {
        var leaveRequest = await _leaveRequestRepository.GetByIdAsync(request.LeaveRequestId, cancellationToken)
            ?? throw new KeyNotFoundException($"Leave request '{request.LeaveRequestId}' not found.");

        // HR sees everything. A Manager sees it if it's one of their
        // reports'. An Employee sees it only if it's their own.
        var allowed = request.CallerRole switch
        {
            "Hr" => true,
            "Manager" => await IsManagerOf(leaveRequest.EmployeeId, request.CallerId, cancellationToken),
            _ => leaveRequest.EmployeeId == request.CallerId
        };

        if (!allowed)
            throw new ForbiddenActionException("You don't have access to this leave request's history.");

        return await _auditLogReadStore.GetForLeaveRequestAsync(request.LeaveRequestId, cancellationToken);
    }

    private async Task<bool> IsManagerOf(Guid employeeId, Guid callerId, CancellationToken ct)
    {
        var employee = await _employeeRepository.GetByIdAsync(employeeId, ct);
        return employee?.ManagerId == callerId;
    }
}
