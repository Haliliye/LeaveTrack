using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Application.LeaveRequests.Queries.GetPendingApprovals;
using MongoDB.Driver;

namespace LeaveTrack.Infrastructure.Persistence.Repositories;

public sealed class PendingApprovalsReadStore : IPendingApprovalsReadStore
{
    private readonly MongoDbContext _context;

    public PendingApprovalsReadStore(MongoDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<PendingApprovalDto>> GetForApproverAsync(
        Guid approverId, string stage, int page, int pageSize, CancellationToken ct = default)
    {
        var filter = stage == "Manager"
            ? Builders<ReadModels.PendingApprovalReadModel>.Filter.Eq(x => x.ManagerId, approverId)
              & Builders<ReadModels.PendingApprovalReadModel>.Filter.Eq(x => x.PendingStage, "Manager")
            : Builders<ReadModels.PendingApprovalReadModel>.Filter.Eq(x => x.PendingStage, "HR");

        var totalCount = await _context.PendingApprovalsView.CountDocumentsAsync(filter, cancellationToken: ct);

        var docs = await _context.PendingApprovalsView.Find(filter)
            .SortBy(x => x.RequestedAtUtc)
            .Skip((page - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync(ct);

        var items = docs.Select(d => new PendingApprovalDto(
            d.LeaveRequestId, d.EmployeeName, d.Department, d.StartDate, d.EndDate,
            d.TotalDays, d.LeaveType, d.RequestedAtUtc)).ToList();

        return new PagedResult<PendingApprovalDto>(items, totalCount, page, pageSize);
    }
}
