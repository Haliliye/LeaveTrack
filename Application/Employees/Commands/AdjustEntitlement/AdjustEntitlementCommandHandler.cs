using LeaveTrack.Application.Common.Interfaces;
using MediatR;

namespace LeaveTrack.Application.Employees.Commands.AdjustEntitlement;

public sealed class AdjustEntitlementCommandHandler : IRequestHandler<AdjustEntitlementCommand>
{
    private readonly IEmployeeRepository _employeeRepository;

    public AdjustEntitlementCommandHandler(IEmployeeRepository employeeRepository)
    {
        _employeeRepository = employeeRepository;
    }

    public async Task Handle(AdjustEntitlementCommand request, CancellationToken cancellationToken)
    {
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, cancellationToken)
            ?? throw new KeyNotFoundException($"Employee '{request.EmployeeId}' not found.");

        employee.SetAnnualEntitlement(request.TotalAnnualDays);

        await _employeeRepository.UpdateAsync(employee, cancellationToken);
    }
}
