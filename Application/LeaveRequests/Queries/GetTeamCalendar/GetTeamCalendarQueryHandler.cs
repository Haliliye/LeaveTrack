using LeaveTrack.Application.Common.Interfaces;
using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Queries.GetTeamCalendar;

public sealed class GetTeamCalendarQueryHandler : IRequestHandler<GetTeamCalendarQuery, List<TeamCalendarEntryDto>>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ILeaveRequestRepository _leaveRequestRepository;

    public GetTeamCalendarQueryHandler(IEmployeeRepository employeeRepository, ILeaveRequestRepository leaveRequestRepository)
    {
        _employeeRepository = employeeRepository;
        _leaveRequestRepository = leaveRequestRepository;
    }

    public async Task<List<TeamCalendarEntryDto>> Handle(GetTeamCalendarQuery request, CancellationToken cancellationToken)
    {
        var employees = await _employeeRepository.GetByDepartmentAsync(request.Department, cancellationToken);
        var employeesById = employees.ToDictionary(e => e.Id, e => e.FullName);

        if (employeesById.Count == 0)
            return new List<TeamCalendarEntryDto>();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var leaveRequests = await _leaveRequestRepository.GetApprovedForEmployeesAsync(
            employeesById.Keys.ToList(), today, cancellationToken);

        return leaveRequests
            .Select(lr => new TeamCalendarEntryDto(
                employeesById.GetValueOrDefault(lr.EmployeeId, "Unknown"),
                lr.Period.StartDate, lr.Period.EndDate, lr.Type.ToString()))
            .OrderBy(x => x.StartDate)
            .ToList();
    }
}
