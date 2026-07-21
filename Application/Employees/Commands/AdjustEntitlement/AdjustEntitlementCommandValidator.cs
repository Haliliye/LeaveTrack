using FluentValidation;

namespace LeaveTrack.Application.Employees.Commands.AdjustEntitlement;

public sealed class AdjustEntitlementCommandValidator : AbstractValidator<AdjustEntitlementCommand>
{
    public AdjustEntitlementCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.TotalAnnualDays).GreaterThanOrEqualTo(0);
    }
}
