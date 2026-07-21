using LeaveTrack.Domain.LeaveRequests;

namespace LeaveTrack.Application.Common.Interfaces;

/// <summary>
/// Port for the write-side repository. Application/Domain depend on this
/// abstraction; Infrastructure provides the MongoDB implementation.
/// </summary>
public interface ILeaveRequestRepository
{
    Task<LeaveRequest?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<bool> HasOverlappingRequestAsync(
        Guid employeeId, DateOnly startDate, DateOnly endDate, CancellationToken ct = default);

    Task<List<LeaveRequest>> GetByEmployeeIdAsync(Guid employeeId, CancellationToken ct = default);

    Task<List<LeaveRequest>> GetApprovedForEmployeesAsync(
        List<Guid> employeeIds, DateOnly fromDate, CancellationToken ct = default);

    Task AddAsync(LeaveRequest leaveRequest, CancellationToken ct = default);

    Task UpdateAsync(LeaveRequest leaveRequest, CancellationToken ct = default);
}
