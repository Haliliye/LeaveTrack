using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Queries.GetTeamCalendar;

/// <summary>"Who's out" for a department — upcoming and current approved
/// leave only (nothing pending, nothing historical).</summary>
public sealed record GetTeamCalendarQuery(string Department) : IRequest<List<TeamCalendarEntryDto>>;

public sealed record TeamCalendarEntryDto(string EmployeeName, DateOnly StartDate, DateOnly EndDate, string Type);
