using MediatR;

namespace LeaveTrack.Application.Notifications.Commands.MarkNotificationRead;

public sealed record MarkNotificationReadCommand(Guid NotificationId, Guid CallerId) : IRequest;
