using LeaveTrack.Application.Common.Interfaces;
using MediatR;

namespace LeaveTrack.Application.Employees.Queries.GetManagersByDepartment;

public sealed class GetManagersByDepartmentQueryHandler
    : IRequestHandler<GetManagersByDepartmentQuery, List<ManagerDto>>
{
    private readonly IEmployeeRepository _employeeRepository;

    public GetManagersByDepartmentQueryHandler(IEmployeeRepository employeeRepository)
    {
        _employeeRepository = employeeRepository;
    }

    public async Task<List<ManagerDto>> Handle(GetManagersByDepartmentQuery request, CancellationToken cancellationToken)
    {
        var managers = await _employeeRepository.GetManagersByDepartmentAsync(request.Department, cancellationToken);
        return managers.Select(m => new ManagerDto(m.Id, m.FullName)).ToList();
    }
}
