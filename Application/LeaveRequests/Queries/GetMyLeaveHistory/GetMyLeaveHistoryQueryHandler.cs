using LeaveTrack.Application.Common.Interfaces;
using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Queries.GetMyLeaveHistory;

public sealed class GetMyLeaveHistoryQueryHandler : IRequestHandler<GetMyLeaveHistoryQuery, MyLeaveHistoryDto>
{
    private readonly ILeaveRequestRepository _leaveRequestRepository;
    private readonly IEmployeeRepository _employeeRepository;

    public GetMyLeaveHistoryQueryHandler(
        ILeaveRequestRepository leaveRequestRepository, IEmployeeRepository employeeRepository)
    {
        _leaveRequestRepository = leaveRequestRepository;
        _employeeRepository = employeeRepository;
    }

    public async Task<MyLeaveHistoryDto> Handle(GetMyLeaveHistoryQuery request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Employee '{request.EmployeeId}' not found.");

        var leaveRequests = await _leaveRequestRepository.GetByEmployeeIdAsync(request.EmployeeId, cancellationToken);

        var summaries = leaveRequests.Select(lr => new LeaveRequestSummaryDto(
            lr.Id, lr.Period.StartDate, lr.Period.EndDate, lr.Period.TotalDays,
            lr.Type.ToString(), lr.Status.ToString(), lr.DecisionReason)).ToList();

        return new MyLeaveHistoryDto(
            employee.Balance.TotalAnnualDays, employee.Balance.UsedDays, employee.Balance.RemainingDays, summaries);
    }
}
