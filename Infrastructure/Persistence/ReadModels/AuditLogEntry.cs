using MongoDB.Bson.Serialization.Attributes;

namespace LeaveTrack.Infrastructure.Persistence.ReadModels;

/// <summary>
/// One row per domain event that happened to a LeaveRequest — a plain
/// append-only log, not something the write model or any command handler
/// reads back. Populated by AuditLogEventHandler subscribing to every
/// LeaveRequest event.
/// </summary>
[BsonIgnoreExtraElements]
public sealed class AuditLogEntry
{
    public Guid LeaveRequestId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public Guid? ActorId { get; set; }
    public string Details { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; }
}
