using FluentAssertions;
using LeaveTrack.Application.Common.Exceptions;
using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Application.LeaveRequests.Commands.CancelLeaveRequest;
using LeaveTrack.Domain.LeaveRequests;
using MediatR;
using Moq;
using Xunit;

namespace LeaveTrack.Tests.Application.LeaveRequests.Commands;

/// <summary>
/// Covers H1 from IMPROVEMENTS.md: cancel must be scoped to the request's
/// own owner. These are handler-level tests with mocked repositories —
/// they exist specifically to lock in the authorization fix so it can't
/// silently regress.
/// </summary>
public class CancelLeaveRequestCommandHandlerTests
{
    private static LeaveRequest CreateValidRequest(Guid employeeId) =>
        LeaveRequest.Create(
            employeeId,
            DateRange.Create(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3))),
            LeaveType.Annual,
            availableBalanceDays: 10,
            hasOverlappingRequest: false);

    [Fact]
    public async Task Handle_WhenCallerIsOwner_CancelsSuccessfully()
    {
        var employeeId = Guid.NewGuid();
        var leaveRequest = CreateValidRequest(employeeId);

        var leaveRequestRepo = new Mock<ILeaveRequestRepository>();
        leaveRequestRepo.Setup(r => r.GetByIdAsync(leaveRequest.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(leaveRequest);

        var handler = new CancelLeaveRequestCommandHandler(leaveRequestRepo.Object, Mock.Of<IPublisher>());

        var act = () => handler.Handle(new CancelLeaveRequestCommand(leaveRequest.Id, employeeId), CancellationToken.None);

        await act.Should().NotThrowAsync();
        leaveRequestRepo.Verify(r => r.UpdateAsync(It.Is<LeaveRequest>(x => x.Status == LeaveRequestStatus.Cancelled), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCallerIsNotOwner_ThrowsForbiddenActionException()
    {
        var ownerId = Guid.NewGuid();
        var someoneElseId = Guid.NewGuid();
        var leaveRequest = CreateValidRequest(ownerId);

        var leaveRequestRepo = new Mock<ILeaveRequestRepository>();
        leaveRequestRepo.Setup(r => r.GetByIdAsync(leaveRequest.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(leaveRequest);

        var handler = new CancelLeaveRequestCommandHandler(leaveRequestRepo.Object, Mock.Of<IPublisher>());

        var act = () => handler.Handle(new CancelLeaveRequestCommand(leaveRequest.Id, someoneElseId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenActionException>();
        leaveRequestRepo.Verify(r => r.UpdateAsync(It.IsAny<LeaveRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenLeaveRequestNotFound_ThrowsKeyNotFoundException()
    {
        var leaveRequestRepo = new Mock<ILeaveRequestRepository>();
        leaveRequestRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((LeaveRequest?)null);

        var handler = new CancelLeaveRequestCommandHandler(leaveRequestRepo.Object, Mock.Of<IPublisher>());

        var act = () => handler.Handle(new CancelLeaveRequestCommand(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }
}
