using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Application.LeaveRequests.Queries.GetLeaveRequestAudit;
using MongoDB.Driver;

namespace LeaveTrack.Infrastructure.Persistence.Repositories;

public sealed class AuditLogReadStore : IAuditLogReadStore
{
    private readonly MongoDbContext _context;

    public AuditLogReadStore(MongoDbContext context)
    {
        _context = context;
    }

    public async Task<List<AuditEntryDto>> GetForLeaveRequestAsync(Guid leaveRequestId, CancellationToken ct = default)
    {
        var entries = await _context.AuditLog
            .Find(x => x.LeaveRequestId == leaveRequestId)
            .SortBy(x => x.OccurredAtUtc)
            .ToListAsync(ct);

        return entries.Select(e => new AuditEntryDto(e.EventType, e.ActorId, e.Details, e.OccurredAtUtc)).ToList();
    }
}
