using MediatR;

namespace LeaveTrack.Application.Employees.Commands.AdjustEntitlement;

/// <summary>HR-only (enforced by [Authorize(Roles = "Hr")] on the controller action).</summary>
public sealed record AdjustEntitlementCommand(Guid EmployeeId, int TotalAnnualDays) : IRequest;
