using System.Security.Claims;
using LeaveTrack.Application.Notifications.Commands.MarkNotificationRead;
using LeaveTrack.Application.Notifications.Queries.GetMyNotifications;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeaveTrack.API.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationsController : ControllerBase
{
    private readonly ISender _sender;

    public NotificationsController(ISender sender)
    {
        _sender = sender;
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>GET /api/notifications — the signed-in user's own notifications, most recent first.</summary>
    [HttpGet]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        var result = await _sender.Send(new GetMyNotificationsQuery(CurrentUserId), ct);
        return Ok(result);
    }

    /// <summary>POST /api/notifications/{id}/read</summary>
    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        await _sender.Send(new MarkNotificationReadCommand(id, CurrentUserId), ct);
        return NoContent();
    }
}
