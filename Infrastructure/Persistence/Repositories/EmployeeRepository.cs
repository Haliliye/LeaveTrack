using LeaveTrack.Application.Common.Exceptions;
using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Domain.Employees;
using MongoDB.Driver;

namespace LeaveTrack.Infrastructure.Persistence.Repositories;

public sealed class EmployeeRepository : IEmployeeRepository
{
    private readonly IMongoCollection<Employee> _collection;

    public EmployeeRepository(MongoDbContext context)
    {
        _collection = context.Employees;
    }

    public Task<Employee?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        // x.Id resolves to Entity.Id (inherited), not a member declared
        // directly on Employee — the driver's expression translator can
        // mis-resolve this to a non-existent "Id" field instead of "_id".
        // Filtering by the raw element name sidesteps that entirely.
        var filter = Builders<Employee>.Filter.Eq("_id", id);
        return _collection.Find(filter).FirstOrDefaultAsync(ct)!;
    }

    public Task AddAsync(Employee employee, CancellationToken ct = default)
        => _collection.InsertOneAsync(employee, cancellationToken: ct);

    public Task<Employee?> GetByEmailAsync(string email, CancellationToken ct = default)
        => _collection.Find(x => x.Email == email).FirstOrDefaultAsync(ct)!;

    public Task<List<Employee>> GetManagersByDepartmentAsync(string department, CancellationToken ct = default)
    {
        var filter = Builders<Employee>.Filter.And(
            Builders<Employee>.Filter.Eq(x => x.Department, department),
            Builders<Employee>.Filter.Eq(x => x.Role, EmployeeRole.Manager));

        return _collection.Find(filter).ToListAsync(ct);
    }

    public Task<bool> AnyAsync(CancellationToken ct = default)
        => _collection.Find(FilterDefinition<Employee>.Empty).AnyAsync(ct);

    public Task<List<Employee>> GetAllAsync(CancellationToken ct = default)
        => _collection.Find(FilterDefinition<Employee>.Empty).SortBy(x => x.FullName).ToListAsync(ct);

    public Task<List<Employee>> GetByRoleAsync(EmployeeRole role, CancellationToken ct = default)
        => _collection.Find(x => x.Role == role).ToListAsync(ct);

    public Task<List<Employee>> GetByDepartmentAsync(string department, CancellationToken ct = default)
        => _collection.Find(x => x.Department == department).SortBy(x => x.FullName).ToListAsync(ct);

    public async Task UpdateAsync(Employee employee, CancellationToken ct = default)
    {
        // Employees get concurrent writes too — e.g. two leave requests
        // for the same person getting HR-approved back to back both
        // deduct the balance; without this check the second write could
        // silently clobber the first's balance change.
        var expectedVersion = employee.Version;
        employee.IncrementVersion();

        var filter = Builders<Employee>.Filter.And(
            Builders<Employee>.Filter.Eq("_id", employee.Id),
            VersionMatchFilter(expectedVersion));

        var result = await _collection.ReplaceOneAsync(filter, employee, cancellationToken: ct);

        if (result.MatchedCount == 0)
        {
            throw new ConcurrencyException(
                $"Employee '{employee.Id}' was changed by someone else in the meantime. Reload and try again.");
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
    private static FilterDefinition<Employee> VersionMatchFilter(int expectedVersion)
    {
        if (expectedVersion != 0)
            return Builders<Employee>.Filter.Eq(x => x.Version, expectedVersion);

        return Builders<Employee>.Filter.Or(
            Builders<Employee>.Filter.Eq(x => x.Version, 0),
            Builders<Employee>.Filter.Exists("version", false));
    }
}
