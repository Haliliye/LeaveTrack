using LeaveTrack.Application.LeaveRequests.Queries.GetPendingApprovals;

namespace LeaveTrack.Application.Common.Interfaces;

/// <summary>Read-only port over the denormalized "pending_approvals_view" collection.</summary>
public interface IPendingApprovalsReadStore
{
    Task<PagedResult<PendingApprovalDto>> GetForApproverAsync(
        Guid approverId, string stage, int page, int pageSize, CancellationToken ct = default);
}
