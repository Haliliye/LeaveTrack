using MediatR;

namespace LeaveTrack.Application.Notifications.Queries.GetMyNotifications;

public sealed record GetMyNotificationsQuery(Guid EmployeeId) : IRequest<List<NotificationDto>>;

public sealed record NotificationDto(Guid Id, string Message, DateTime CreatedAtUtc, bool Read);
