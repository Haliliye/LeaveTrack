using LeaveTrack.Domain.Employees;

namespace LeaveTrack.Application.Common.Interfaces;

public interface IEmployeeRepository
{
    Task<Employee?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Employee?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<List<Employee>> GetManagersByDepartmentAsync(string department, CancellationToken ct = default);
    Task<List<Employee>> GetByDepartmentAsync(string department, CancellationToken ct = default);
    Task<List<Employee>> GetByRoleAsync(EmployeeRole role, CancellationToken ct = default);
    Task<List<Employee>> GetAllAsync(CancellationToken ct = default);
    Task<bool> AnyAsync(CancellationToken ct = default);
    Task AddAsync(Employee employee, CancellationToken ct = default);
    Task UpdateAsync(Employee employee, CancellationToken ct = default);
}
