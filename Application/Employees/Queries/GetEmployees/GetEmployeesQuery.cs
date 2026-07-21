using MediatR;

namespace LeaveTrack.Application.Employees.Queries.GetEmployees;

/// <summary>HR-only employee directory, used to browse and adjust entitlements.</summary>
public sealed record GetEmployeesQuery : IRequest<List<EmployeeDirectoryDto>>;

public sealed record EmployeeDirectoryDto(
    Guid Id,
    string FullName,
    string Email,
    string Department,
    string Role,
    int TotalAnnualDays,
    int UsedDays,
    int RemainingDays);
