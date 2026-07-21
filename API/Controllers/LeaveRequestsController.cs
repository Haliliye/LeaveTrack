using System.Security.Claims;
using LeaveTrack.Application.LeaveRequests.Commands.ApproveLeaveByHr;
using LeaveTrack.Application.LeaveRequests.Commands.ApproveLeaveByManager;
using LeaveTrack.Application.LeaveRequests.Commands.CancelLeaveRequest;
using LeaveTrack.Application.LeaveRequests.Commands.RejectLeaveRequest;
using LeaveTrack.Application.LeaveRequests.Commands.RequestLeave;
using LeaveTrack.Application.LeaveRequests.Queries.GetLeaveRequestAudit;
using LeaveTrack.Application.LeaveRequests.Queries.GetMyLeaveHistory;
using LeaveTrack.Application.LeaveRequests.Queries.GetTeamCalendar;
using LeaveTrack.Application.LeaveRequests.Queries.GetPendingApprovals;
using LeaveTrack.Domain.LeaveRequests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeaveTrack.API.Controllers;

[ApiController]
[Route("api/leave-requests")]
[Authorize]
public sealed class LeaveRequestsController : ControllerBase
{
    private readonly ISender _sender;

    public LeaveRequestsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>Every id used below comes from the caller's own JWT, never
    /// from the request body/query — a client can only ever act as itself.</summary>
    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>The caller's role, also from the token — used by Reject to
    /// decide which scope check applies (assigned-manager vs. any-HR).</summary>
    private string CurrentUserRole => User.FindFirstValue(ClaimTypes.Role)!;

    /// <summary>POST /api/leave-requests — command endpoint. Any authenticated
    /// employee/manager/HR user can request leave, always for themselves.</summary>
    [HttpPost]
    public async Task<IActionResult> RequestLeave(RequestLeaveBody body, CancellationToken ct)
    {
        var command = new RequestLeaveCommand(CurrentUserId, body.StartDate, body.EndDate, body.Type);
        var id = await _sender.Send(command, ct);
        return CreatedAtAction(nameof(RequestLeave), new { id }, new { id });
    }

    /// <summary>GET /api/leave-requests/team-calendar?department=Engineering — "who's out",
    /// upcoming/current approved leave only. Any signed-in user can view any department's.</summary>
    [HttpGet("team-calendar")]
    public async Task<IActionResult> GetTeamCalendar([FromQuery] string department, CancellationToken ct)
    {
        var result = await _sender.Send(new GetTeamCalendarQuery(department), ct);
        return Ok(result);
    }

    /// <summary>GET /api/leave-requests/mine — an employee's own history + current balance.</summary>
    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        var result = await _sender.Send(new GetMyLeaveHistoryQuery(CurrentUserId), ct);
        return Ok(result);
    }

    /// <summary>GET /api/leave-requests/pending/manager?page=1&pageSize=50 — only the signed-in
    /// manager's own reports show up (scoped by their id, from the token).</summary>
    [Authorize(Roles = "Manager")]
    [HttpGet("pending/manager")]
    public async Task<IActionResult> GetPendingForManager([FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        var result = await _sender.Send(new GetPendingApprovalsQuery(CurrentUserId, "Manager", page, pageSize), ct);
        return Ok(result);
    }

    /// <summary>GET /api/leave-requests/pending/hr?page=1&pageSize=50</summary>
    [Authorize(Roles = "Hr")]
    [HttpGet("pending/hr")]
    public async Task<IActionResult> GetPendingForHr([FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        var result = await _sender.Send(new GetPendingApprovalsQuery(CurrentUserId, "HR", page, pageSize), ct);
        return Ok(result);
    }

    /// <summary>POST /api/leave-requests/{id}/approve-by-manager</summary>
    [Authorize(Roles = "Manager")]
    [HttpPost("{id:guid}/approve-by-manager")]
    public async Task<IActionResult> ApproveByManager(Guid id, CancellationToken ct)
    {
        await _sender.Send(new ApproveLeaveByManagerCommand(id, CurrentUserId), ct);
        return NoContent();
    }

    /// <summary>POST /api/leave-requests/{id}/approve-by-hr</summary>
    [Authorize(Roles = "Hr")]
    [HttpPost("{id:guid}/approve-by-hr")]
    public async Task<IActionResult> ApproveByHr(Guid id, CancellationToken ct)
    {
        await _sender.Send(new ApproveLeaveByHrCommand(id, CurrentUserId), ct);
        return NoContent();
    }

    /// <summary>POST /api/leave-requests/{id}/reject — either stage's approver can reject,
    /// but only if they're actually the assigned manager / an HR user for that stage
    /// (RejectLeaveRequestCommandHandler enforces the specific scope check).</summary>
    [Authorize(Roles = "Manager,Hr")]
    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, [FromBody] RejectBody body, CancellationToken ct)
    {
        await _sender.Send(new RejectLeaveRequestCommand(id, CurrentUserId, CurrentUserRole, body.Reason), ct);
        return NoContent();
    }

    /// <summary>GET /api/leave-requests/{id}/audit — who did what and when.
    /// Scoped in the handler: HR sees any, a Manager sees their own reports',
    /// an Employee sees only their own.</summary>
    [HttpGet("{id:guid}/audit")]
    public async Task<IActionResult> GetAudit(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new GetLeaveRequestAuditQuery(id, CurrentUserId, CurrentUserRole), ct);
        return Ok(result);
    }

    /// <summary>POST /api/leave-requests/{id}/cancel — an employee cancelling their own request.</summary>
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _sender.Send(new CancelLeaveRequestCommand(id, CurrentUserId), ct);
        return NoContent();
    }
}

// Request-body shapes with no id fields — every actor id is derived from
// the token (CurrentUserId), never accepted from the client.
public sealed record RequestLeaveBody(DateOnly StartDate, DateOnly EndDate, LeaveType Type);
public sealed record RejectBody(string Reason);
