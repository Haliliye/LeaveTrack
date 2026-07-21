using FluentValidation;

namespace LeaveTrack.Application.LeaveRequests.Commands.ApproveLeaveByHr;

public sealed class ApproveLeaveByHrCommandValidator : AbstractValidator<ApproveLeaveByHrCommand>
{
    public ApproveLeaveByHrCommandValidator()
    {
        RuleFor(x => x.LeaveRequestId).NotEmpty();
        RuleFor(x => x.HrUserId).NotEmpty();
    }
}
