using LeaveTrack.Application.Common.Interfaces;
using MediatR;

namespace LeaveTrack.Application.Notifications.Queries.GetMyNotifications;

public sealed class GetMyNotificationsQueryHandler : IRequestHandler<GetMyNotificationsQuery, List<NotificationDto>>
{
    private readonly INotificationsReadStore _readStore;

    public GetMyNotificationsQueryHandler(INotificationsReadStore readStore)
    {
        _readStore = readStore;
    }

    public Task<List<NotificationDto>> Handle(GetMyNotificationsQuery request, CancellationToken cancellationToken)
        => _readStore.GetForRecipientAsync(request.EmployeeId, cancellationToken);
}
