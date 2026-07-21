using MediatR;

namespace LeaveTrack.Domain.Common;

/// <summary>
/// Marker interface for domain events. Implements INotification so MediatR
/// can dispatch them to handlers (which typically update read models).
/// </summary>
public interface IDomainEvent : INotification
{
    DateTime OccurredOnUtc { get; }
}
