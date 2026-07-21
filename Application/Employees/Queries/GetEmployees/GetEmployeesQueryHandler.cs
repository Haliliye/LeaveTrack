using LeaveTrack.Application.Common.Interfaces;
using MediatR;

namespace LeaveTrack.Application.Employees.Queries.GetEmployees;

public sealed class GetEmployeesQueryHandler : IRequestHandler<GetEmployeesQuery, List<EmployeeDirectoryDto>>
{
    private readonly IEmployeeRepository _employeeRepository;

    public GetEmployeesQueryHandler(IEmployeeRepository employeeRepository)
    {
        _employeeRepository = employeeRepository;
    }

    public async Task<List<EmployeeDirectoryDto>> Handle(GetEmployeesQuery request, CancellationToken cancellationToken)
    {
        var employees = await _employeeRepository.GetAllAsync(cancellationToken);

        return employees.Select(e => new EmployeeDirectoryDto(
            e.Id, e.FullName, e.Email, e.Department, e.Role.ToString(),
            e.Balance.TotalAnnualDays, e.Balance.UsedDays, e.Balance.RemainingDays)).ToList();
    }
}
