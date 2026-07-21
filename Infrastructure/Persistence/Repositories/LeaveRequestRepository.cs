using LeaveTrack.Application.Common.Exceptions;
using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Domain.LeaveRequests;
using MongoDB.Driver;

namespace LeaveTrack.Infrastructure.Persistence.Repositories;

/// <summary>
/// Write-side repository. Talks only to the "leave_requests" collection —
/// never to read-model collections. Mapping of the aggregate's private
/// setters is handled via a BsonClassMap registered at startup (see
/// Program.cs), so the domain model stays persistence-ignorant.
/// </summary>
public sealed class LeaveRequestRepository : ILeaveRequestRepository
{
    private readonly IMongoCollection<LeaveRequest> _collection;

    public LeaveRequestRepository(MongoDbContext context)
    {
        _collection = context.LeaveRequests;
    }

    public Task<LeaveRequest?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        // See EmployeeRepository for why we filter by raw "_id" instead of
        // the LINQ expression x.Id == id (Id is inherited from Entity).
        var filter = Builders<LeaveRequest>.Filter.Eq("_id", id);
        return _collection.Find(filter).FirstOrDefaultAsync(ct)!;
    }

    public async Task<bool> HasOverlappingRequestAsync(
        Guid employeeId, DateOnly startDate, DateOnly endDate, CancellationToken ct = default)
    {
        var activeStatuses = new[]
        {
            LeaveRequestStatus.PendingManagerApproval,
            LeaveRequestStatus.PendingHrApproval,
            LeaveRequestStatus.Approved
        };

        // Overlap condition: existing.Start <= new.End AND new.Start <= existing.End
        var filter = Builders<LeaveRequest>.Filter.And(
            Builders<LeaveRequest>.Filter.Eq(x => x.EmployeeId, employeeId),
            Builders<LeaveRequest>.Filter.In(x => x.Status, activeStatuses),
            Builders<LeaveRequest>.Filter.Lte(x => x.Period.StartDate, endDate),
            Builders<LeaveRequest>.Filter.Gte(x => x.Period.EndDate, startDate));

        return await _collection.Find(filter).AnyAsync(ct);
    }

    public Task AddAsync(LeaveRequest leaveRequest, CancellationToken ct = default)
        => _collection.InsertOneAsync(leaveRequest, cancellationToken: ct);

    public Task<List<LeaveRequest>> GetByEmployeeIdAsync(Guid employeeId, CancellationToken ct = default)
        => _collection.Find(x => x.EmployeeId == employeeId)
            .SortByDescending(x => x.CreatedAtUtc)
            .ToListAsync(ct);

    public Task<List<LeaveRequest>> GetApprovedForEmployeesAsync(
        List<Guid> employeeIds, DateOnly fromDate, CancellationToken ct = default)
    {
        var filter = Builders<LeaveRequest>.Filter.And(
            Builders<LeaveRequest>.Filter.In(x => x.EmployeeId, employeeIds),
            Builders<LeaveRequest>.Filter.Eq(x => x.Status, LeaveRequestStatus.Approved),
            Builders<LeaveRequest>.Filter.Gte(x => x.Period.EndDate, fromDate));

        return _collection.Find(filter).SortBy(x => x.EmployeeId).ToListAsync(ct);
    }

    public async Task UpdateAsync(LeaveRequest leaveRequest, CancellationToken ct = default)
    {
        var expectedVersion = leaveRequest.Version;
        leaveRequest.IncrementVersion();

        var filter = Builders<LeaveRequest>.Filter.And(
            Builders<LeaveRequest>.Filter.Eq("_id", leaveRequest.Id),
            VersionMatchFilter(expectedVersion));

        var result = await _collection.ReplaceOneAsync(filter, leaveRequest, cancellationToken: ct);

        if (result.MatchedCount == 0)
        {
            throw new ConcurrencyException(
                $"Leave request '{leaveRequest.Id}' was changed by someone else in the meantime. " +
                "Reload and try again.");
        }
    }

    /// <summary>
    /// A document written before the Version field existed on AggregateRoot
    /// has no "version" element at all — MongoDB's equality filter
    /// { version: 0 } does NOT match a missing field, so without this,
    /// every update against a pre-existing record would incorrectly (and
    /// permanently) look like a concurrency conflict. Treat "field is
    /// absent" as equivalent to version 0 for that one case.
    /// </summary>
    private static FilterDefinition<LeaveRequest> VersionMatchFilter(int expectedVersion)
    {
        if (expectedVersion != 0)
            return Builders<LeaveRequest>.Filter.Eq(x => x.Version, expectedVersion);

        return Builders<LeaveRequest>.Filter.Or(
            Builders<LeaveRequest>.Filter.Eq(x => x.Version, 0),
            Builders<LeaveRequest>.Filter.Exists("version", false));
    }
}
