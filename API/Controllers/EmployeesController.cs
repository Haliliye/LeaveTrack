using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Application.Employees.Commands.AdjustEntitlement;
using LeaveTrack.Application.Employees.Commands.CreateEmployee;
using LeaveTrack.Application.Employees.Queries.GetEmployees;
using LeaveTrack.Application.Employees.Queries.GetManagersByDepartment;
using LeaveTrack.Domain.Employees;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeaveTrack.API.Controllers;

[ApiController]
[Route("api/employees")]
public sealed class EmployeesController : ControllerBase
{
    private readonly ISender _sender;
    private readonly IEmployeeRepository _employeeRepository;

    public EmployeesController(ISender sender, IEmployeeRepository employeeRepository)
    {
        _sender = sender;
        _employeeRepository = employeeRepository;
    }

    /// <summary>POST /api/employees — registration. Anonymous by necessity
    /// (nobody has a token yet), but privileged roles are locked down:
    /// self-serve signup can only create Employee accounts. The one
    /// exception is bootstrapping a brand-new deployment that has no
    /// accounts at all yet — otherwise, creating a Manager or Hr account
    /// requires already being signed in as Hr.</summary>
    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Create(CreateEmployeeCommand command, CancellationToken ct)
    {
        if (command.Role != EmployeeRole.Employee)
        {
            var systemHasAnyAccounts = await _employeeRepository.AnyAsync(ct);
            var callerIsHr = User.Identity?.IsAuthenticated == true && User.IsInRole("Hr");

            if (systemHasAnyAccounts && !callerIsHr)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    error = "Manager and HR accounts can only be created by an existing HR user " +
                             "(or as the very first account when setting up a brand-new system)."
                });
            }
        }

        var id = await _sender.Send(command, ct);
        return CreatedAtAction(nameof(Create), new { id }, new { id });
    }

    /// <summary>GET /api/employees/managers?department=Engineering — lets the
    /// registration form offer real manager accounts instead of a typed-in id.
    /// Anonymous for the same reason as Create: needed before login exists.</summary>
    [AllowAnonymous]
    [HttpGet("managers")]
    public async Task<IActionResult> GetManagers([FromQuery] string department, CancellationToken ct)
    {
        var result = await _sender.Send(new GetManagersByDepartmentQuery(department), ct);
        return Ok(result);
    }

    /// <summary>GET /api/employees — HR-only directory (M3: entitlements are HR-managed).</summary>
    [Authorize(Roles = "Hr")]
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await _sender.Send(new GetEmployeesQuery(), ct);
        return Ok(result);
    }

    /// <summary>PATCH /api/employees/{id}/entitlement — HR-only.</summary>
    [Authorize(Roles = "Hr")]
    [HttpPatch("{id:guid}/entitlement")]
    public async Task<IActionResult> AdjustEntitlement(Guid id, [FromBody] AdjustEntitlementBody body, CancellationToken ct)
    {
        await _sender.Send(new AdjustEntitlementCommand(id, body.TotalAnnualDays), ct);
        return NoContent();
    }
}

public sealed record AdjustEntitlementBody(int TotalAnnualDays);
