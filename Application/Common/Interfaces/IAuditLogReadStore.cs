using LeaveTrack.Application.LeaveRequests.Queries.GetLeaveRequestAudit;

namespace LeaveTrack.Application.Common.Interfaces;

public interface IAuditLogReadStore
{
    Task<List<AuditEntryDto>> GetForLeaveRequestAsync(Guid leaveRequestId, CancellationToken ct = default);
}
