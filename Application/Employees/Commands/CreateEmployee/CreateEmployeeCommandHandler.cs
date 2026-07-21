using LeaveTrack.Application.Common.Exceptions;
using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Domain.Employees;
using MediatR;

namespace LeaveTrack.Application.Employees.Commands.CreateEmployee;

public sealed class CreateEmployeeCommandHandler : IRequestHandler<CreateEmployeeCommand, Guid>
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPasswordHasher _passwordHasher;

    public CreateEmployeeCommandHandler(IEmployeeRepository employeeRepository, IPasswordHasher passwordHasher)
    {
        _employeeRepository = employeeRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<Guid> Handle(CreateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var existing = await _employeeRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (existing is not null)
            throw new DuplicateEmailException(request.Email);

        // Hashing happens here, at the boundary — the domain (Employee.Create)
        // only ever sees the resulting hash, never the plaintext password.
        var passwordHash = _passwordHasher.Hash(request.Password);

        var employee = Employee.Create(
            request.FullName, request.Email, request.Department, request.ManagerId,
            request.AnnualLeaveDays, request.Role, passwordHash);

        await _employeeRepository.AddAsync(employee, cancellationToken);

        return employee.Id;
    }
}
