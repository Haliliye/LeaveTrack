using LeaveTrack.Domain.Employees;
using LeaveTrack.Domain.LeaveRequests;
using LeaveTrack.Infrastructure.Persistence.ReadModels;
using MongoDB.Driver;

namespace LeaveTrack.Infrastructure.Persistence;

public sealed class MongoDbContext
{
    private readonly IMongoDatabase _database;

    public MongoDbContext(IMongoClient client, string databaseName)
    {
        _database = client.GetDatabase(databaseName);
    }

    // ---- Write-side collections (source of truth) ----
    public IMongoCollection<LeaveRequest> LeaveRequests => _database.GetCollection<LeaveRequest>("leave_requests");
    public IMongoCollection<Employee> Employees => _database.GetCollection<Employee>("employees");

    // ---- Read-side collections (denormalized projections) ----
    public IMongoCollection<PendingApprovalReadModel> PendingApprovalsView =>
        _database.GetCollection<PendingApprovalReadModel>("pending_approvals_view");

    public IMongoCollection<AuditLogEntry> AuditLog =>
        _database.GetCollection<AuditLogEntry>("audit_log");

    public IMongoCollection<NotificationEntry> Notifications =>
        _database.GetCollection<NotificationEntry>("notifications");

    /// <summary>
    /// Called once at startup (see Program.cs). CreateOneAsync is
    /// idempotent — safe to run on every app start, it's a no-op once the
    /// index already exists.
    /// </summary>
    public async Task EnsureIndexesAsync(CancellationToken ct = default)
    {
        // A duplicate-email race (two concurrent registrations for the same
        // address) can't be fully prevented by the "check then insert"
        // pattern in CreateEmployeeCommandHandler alone — this unique index
        // is the actual guarantee; the handler's check is just a friendlier
        // error message for the common case.
        var emailIndex = new CreateIndexModel<Employee>(
            Builders<Employee>.IndexKeys.Ascending(x => x.Email),
            new CreateIndexOptions { Unique = true, Name = "ux_employees_email" });
        await Employees.Indexes.CreateOneAsync(emailIndex, cancellationToken: ct);

        // Speeds up HasOverlappingRequestAsync, which always filters by
        // employeeId (+ status) before touching the date range.
        var overlapIndex = new CreateIndexModel<LeaveRequest>(
            Builders<LeaveRequest>.IndexKeys.Ascending(x => x.EmployeeId).Ascending(x => x.Status),
            new CreateIndexOptions { Name = "ix_leaverequests_employee_status" });
        await LeaveRequests.Indexes.CreateOneAsync(overlapIndex, cancellationToken: ct);

        // The two queries the pending-approvals screen actually runs:
        // "this manager's Manager-stage items" and "all HR-stage items".
        var managerQueueIndex = new CreateIndexModel<PendingApprovalReadModel>(
            Builders<PendingApprovalReadModel>.IndexKeys.Ascending(x => x.ManagerId).Ascending(x => x.PendingStage),
            new CreateIndexOptions { Name = "ix_pendingview_manager_stage" });
        await PendingApprovalsView.Indexes.CreateOneAsync(managerQueueIndex, cancellationToken: ct);

        var stageIndex = new CreateIndexModel<PendingApprovalReadModel>(
            Builders<PendingApprovalReadModel>.IndexKeys.Ascending(x => x.PendingStage),
            new CreateIndexOptions { Name = "ix_pendingview_stage" });
        await PendingApprovalsView.Indexes.CreateOneAsync(stageIndex, cancellationToken: ct);

        var auditIndex = new CreateIndexModel<AuditLogEntry>(
            Builders<AuditLogEntry>.IndexKeys.Ascending(x => x.LeaveRequestId).Ascending(x => x.OccurredAtUtc),
            new CreateIndexOptions { Name = "ix_auditlog_leaverequest" });
        await AuditLog.Indexes.CreateOneAsync(auditIndex, cancellationToken: ct);

        var notificationsIndex = new CreateIndexModel<NotificationEntry>(
            Builders<NotificationEntry>.IndexKeys.Ascending(x => x.RecipientEmployeeId).Descending(x => x.CreatedAtUtc),
            new CreateIndexOptions { Name = "ix_notifications_recipient" });
        await Notifications.Indexes.CreateOneAsync(notificationsIndex, cancellationToken: ct);
    }
}
