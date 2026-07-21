namespace LeaveTrack.Domain.Employees;

/// <summary>
/// Drives both business logic (who can approve what) and API authorization
/// ([Authorize(Roles = ...)]) — the same enum backs both, so there's no
/// separate "permissions" concept to keep in sync with the domain.
/// </summary>
public enum EmployeeRole
{
    Employee = 0,
    Manager = 1,
    Hr = 2
}
