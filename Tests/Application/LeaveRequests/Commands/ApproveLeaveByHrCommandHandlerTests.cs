using FluentAssertions;
using LeaveTrack.Application.Common.Exceptions;
using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Application.LeaveRequests.Commands.ApproveLeaveByHr;
using LeaveTrack.Domain.LeaveRequests;
using MediatR;
using Moq;
using Xunit;

namespace LeaveTrack.Tests.Application.LeaveRequests.Commands;

public class ApproveLeaveByHrCommandHandlerTests
{
    private static LeaveRequest CreateAtHrStage(Guid employeeId, bool hasManager = true)
    {
        var request = LeaveRequest.Create(
            employeeId,
            DateRange.Create(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3))),
            LeaveType.Annual,
            availableBalanceDays: 10,
            hasOverlappingRequest: false,
            requesterHasManager: hasManager);

        if (hasManager)
            request.ApproveByManager(Guid.NewGuid());

        return request;
    }

    [Fact]
    public async Task Handle_WhenCallerIsNotTheRequester_ApprovesSuccessfully()
    {
        var employeeId = Guid.NewGuid();
        var leaveRequest = CreateAtHrStage(employeeId);

        var leaveRequestRepo = new Mock<ILeaveRequestRepository>();
        leaveRequestRepo.Setup(r => r.GetByIdAsync(leaveRequest.Id, It.IsAny<CancellationToken>())).ReturnsAsync(leaveRequest);

        var handler = new ApproveLeaveByHrCommandHandler(leaveRequestRepo.Object, Mock.Of<IPublisher>());

        var act = () => handler.Handle(new ApproveLeaveByHrCommand(leaveRequest.Id, Guid.NewGuid()), CancellationToken.None);

        await act.Should().NotThrowAsync();
        leaveRequestRepo.Verify(r => r.UpdateAsync(
            It.Is<LeaveRequest>(x => x.Status == LeaveRequestStatus.Approved), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCallerIsTheRequesterThemselves_ThrowsForbiddenActionException()
    {
        // An HR account with no manager on file has their own request
        // land in the same HR-stage queue everyone else's does — this is
        // the conflict-of-interest case that guard exists for.
        var hrUserId = Guid.NewGuid();
        var leaveRequest = CreateAtHrStage(hrUserId, hasManager: false);

        var leaveRequestRepo = new Mock<ILeaveRequestRepository>();
        leaveRequestRepo.Setup(r => r.GetByIdAsync(leaveRequest.Id, It.IsAny<CancellationToken>())).ReturnsAsync(leaveRequest);

        var handler = new ApproveLeaveByHrCommandHandler(leaveRequestRepo.Object, Mock.Of<IPublisher>());

        var act = () => handler.Handle(new ApproveLeaveByHrCommand(leaveRequest.Id, hrUserId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenActionException>();
        leaveRequestRepo.Verify(r => r.UpdateAsync(It.IsAny<LeaveRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenLeaveRequestNotFound_ThrowsKeyNotFoundException()
    {
        var leaveRequestRepo = new Mock<ILeaveRequestRepository>();
        leaveRequestRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((LeaveRequest?)null);

        var handler = new ApproveLeaveByHrCommandHandler(leaveRequestRepo.Object, Mock.Of<IPublisher>());

        var act = () => handler.Handle(new ApproveLeaveByHrCommand(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }
}
