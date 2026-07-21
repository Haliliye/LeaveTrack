using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Queries.GetLeaveRequestAudit;

public sealed record GetLeaveRequestAuditQuery(
    Guid LeaveRequestId, Guid CallerId, string CallerRole) : IRequest<List<AuditEntryDto>>;

public sealed record AuditEntryDto(string EventType, Guid? ActorId, string Details, DateTime OccurredAtUtc);
