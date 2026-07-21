using LeaveTrack.Application.Common.Interfaces;
using MediatR;

namespace LeaveTrack.Application.Notifications.Commands.MarkNotificationRead;

public sealed class MarkNotificationReadCommandHandler : IRequestHandler<MarkNotificationReadCommand>
{
    private readonly INotificationsReadStore _readStore;

    public MarkNotificationReadCommandHandler(INotificationsReadStore readStore)
    {
        _readStore = readStore;
    }

    public Task Handle(MarkNotificationReadCommand request, CancellationToken cancellationToken)
        => _readStore.MarkReadAsync(request.NotificationId, request.CallerId, cancellationToken);
}
