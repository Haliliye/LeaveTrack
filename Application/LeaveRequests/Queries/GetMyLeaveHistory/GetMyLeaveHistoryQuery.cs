using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Queries.GetMyLeaveHistory;

public sealed record GetMyLeaveHistoryQuery(Guid EmployeeId) : IRequest<MyLeaveHistoryDto>;

public sealed record MyLeaveHistoryDto(
    int TotalAnnualDays,
    int UsedDays,
    int RemainingDays,
    List<LeaveRequestSummaryDto> Requests);

public sealed record LeaveRequestSummaryDto(
    Guid Id,
    DateOnly StartDate,
    DateOnly EndDate,
    int TotalDays,
    string Type,
    string Status,
    string? DecisionReason);
