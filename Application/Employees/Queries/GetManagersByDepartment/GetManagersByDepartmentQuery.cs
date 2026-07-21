using MediatR;

namespace LeaveTrack.Application.Employees.Queries.GetManagersByDepartment;

/// <summary>
/// Lets the registration form show real manager accounts to pick from,
/// instead of asking a new employee to know their manager's GUID.
/// </summary>
public sealed record GetManagersByDepartmentQuery(string Department) : IRequest<List<ManagerDto>>;

public sealed record ManagerDto(Guid Id, string FullName);
