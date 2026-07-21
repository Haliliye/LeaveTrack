using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Queries.GetPendingApprovals;

/// <summary>
/// Query = request for data, never mutates state. Reads directly from
/// the "pending_approvals_view" MongoDB collection — no aggregates, no
/// domain layer involved, just a projection tailored to this screen.
/// </summary>
public sealed record GetPendingApprovalsQuery(
    Guid ApproverId, string Stage, int Page = 1, int PageSize = 50) : IRequest<PagedResult<PendingApprovalDto>>;

public sealed record PendingApprovalDto(
    Guid LeaveRequestId,
    string EmployeeName,
    string Department,
    DateOnly StartDate,
    DateOnly EndDate,
    int TotalDays,
    string LeaveType,
    DateTime RequestedAtUtc);

public sealed record PagedResult<T>(List<T> Items, long TotalCount, int Page, int PageSize);
