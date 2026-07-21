using MongoDB.Bson.Serialization.Attributes;

namespace LeaveTrack.Infrastructure.Persistence.ReadModels;

/// <summary>
/// Denormalized document living in its own MongoDB collection
/// ("pending_approvals_view"), kept in sync by LeaveRequestedEventHandler /
/// LeaveApprovedByManagerEventHandler. It exists purely to make the
/// manager/HR "things waiting on me" screen a single-document read with
/// no joins across LeaveRequest/Employee, however the write model is shaped.
/// </summary>
// This class has no property mapped to "_id", so MongoDB auto-generates one
// on insert (an ObjectId with no C# property behind it). Without this
// attribute, deserializing that field back out throws a FormatException.
[BsonIgnoreExtraElements]
public sealed class PendingApprovalReadModel
{
    public Guid LeaveRequestId { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int TotalDays { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public string PendingStage { get; set; } = string.Empty; // "Manager" | "HR"
    public Guid? ManagerId { get; set; }
    public DateTime RequestedAtUtc { get; set; }
}
