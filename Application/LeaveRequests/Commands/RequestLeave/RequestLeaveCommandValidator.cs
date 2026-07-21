using FluentValidation;

namespace LeaveTrack.Application.LeaveRequests.Commands.RequestLeave;

/// <summary>
/// Input validation (malformed/missing data) — separate from domain
/// invariants (business rules), which live in the LeaveRequest aggregate
/// and are enforced regardless of caller.
/// </summary>
public sealed class RequestLeaveCommandValidator : AbstractValidator<RequestLeaveCommand>
{
    public RequestLeaveCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .WithMessage("End date cannot be before start date.");

        RuleFor(x => x.StartDate)
            .GreaterThanOrEqualTo(DateOnly.FromDateTime(DateTime.UtcNow.Date))
            .WithMessage("Cannot request leave in the past.");
    }
}
