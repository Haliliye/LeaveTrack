using MongoDB.Bson.Serialization.Attributes;

namespace LeaveTrack.Infrastructure.Persistence.ReadModels;

/// <summary>
/// In-app notifications — deliberately not email. Sending real email
/// would need SMTP credentials configured for this to work at all, which
/// isn't something a demo/interview project should depend on; this gets
/// the same "someone should hear about this" value without an external
/// dependency that could silently fail or need secrets nobody has.
/// </summary>
[BsonIgnoreExtraElements]
public sealed class NotificationEntry
{
    public Guid Id { get; set; }
    public Guid RecipientEmployeeId { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public bool Read { get; set; }
}
