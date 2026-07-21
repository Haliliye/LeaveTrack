using FluentValidation;

namespace LeaveTrack.Application.LeaveRequests.Commands.ApproveLeaveByManager;

public sealed class ApproveLeaveByManagerCommandValidator : AbstractValidator<ApproveLeaveByManagerCommand>
{
    public ApproveLeaveByManagerCommandValidator()
    {
        RuleFor(x => x.LeaveRequestId).NotEmpty();
        RuleFor(x => x.ManagerId).NotEmpty();
    }
}
