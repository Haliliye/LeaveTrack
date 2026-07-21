using FluentAssertions;
using LeaveTrack.Application.Common.Exceptions;
using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Application.LeaveRequests.Commands.ApproveLeaveByManager;
using LeaveTrack.Domain.Employees;
using LeaveTrack.Domain.LeaveRequests;
using MediatR;
using Moq;
using Xunit;

namespace LeaveTrack.Tests.Application.LeaveRequests.Commands;

/// <summary>Covers H2: a manager can only approve requests from their own reports.</summary>
public class ApproveLeaveByManagerCommandHandlerTests
{
    private static LeaveRequest CreateValidRequest(Guid employeeId) =>
        LeaveRequest.Create(
            employeeId,
            DateRange.Create(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3))),
            LeaveType.Annual,
            availableBalanceDays: 10,
            hasOverlappingRequest: false);

    private static Employee CreateEmployee(Guid managerId) =>
        Employee.Create("Test Employee", "employee@test.com", "Engineering", managerId, 20, EmployeeRole.Employee, "hash");

    [Fact]
    public async Task Handle_WhenCallerIsAssignedManager_ApprovesSuccessfully()
    {
        var managerId = Guid.NewGuid();
        var employee = CreateEmployee(managerId);
        var leaveRequest = CreateValidRequest(employee.Id);

        var leaveRequestRepo = new Mock<ILeaveRequestRepository>();
        leaveRequestRepo.Setup(r => r.GetByIdAsync(leaveRequest.Id, It.IsAny<CancellationToken>())).ReturnsAsync(leaveRequest);
        var employeeRepo = new Mock<IEmployeeRepository>();
        employeeRepo.Setup(r => r.GetByIdAsync(employee.Id, It.IsAny<CancellationToken>())).ReturnsAsync(employee);

        var handler = new ApproveLeaveByManagerCommandHandler(leaveRequestRepo.Object, employeeRepo.Object, Mock.Of<IPublisher>());

        var act = () => handler.Handle(new ApproveLeaveByManagerCommand(leaveRequest.Id, managerId), CancellationToken.None);

        await act.Should().NotThrowAsync();
        leaveRequestRepo.Verify(r => r.UpdateAsync(
            It.Is<LeaveRequest>(x => x.Status == LeaveRequestStatus.PendingHrApproval), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCallerIsNotAssignedManager_ThrowsForbiddenActionException()
    {
        var actualManagerId = Guid.NewGuid();
        var impostorManagerId = Guid.NewGuid();
        var employee = CreateEmployee(actualManagerId);
        var leaveRequest = CreateValidRequest(employee.Id);

        var leaveRequestRepo = new Mock<ILeaveRequestRepository>();
        leaveRequestRepo.Setup(r => r.GetByIdAsync(leaveRequest.Id, It.IsAny<CancellationToken>())).ReturnsAsync(leaveRequest);
        var employeeRepo = new Mock<IEmployeeRepository>();
        employeeRepo.Setup(r => r.GetByIdAsync(employee.Id, It.IsAny<CancellationToken>())).ReturnsAsync(employee);

        var handler = new ApproveLeaveByManagerCommandHandler(leaveRequestRepo.Object, employeeRepo.Object, Mock.Of<IPublisher>());

        var act = () => handler.Handle(new ApproveLeaveByManagerCommand(leaveRequest.Id, impostorManagerId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenActionException>();
        leaveRequestRepo.Verify(r => r.UpdateAsync(It.IsAny<LeaveRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenEmployeeNotFound_ThrowsKeyNotFoundException()
    {
        var leaveRequest = CreateValidRequest(Guid.NewGuid());

        var leaveRequestRepo = new Mock<ILeaveRequestRepository>();
        leaveRequestRepo.Setup(r => r.GetByIdAsync(leaveRequest.Id, It.IsAny<CancellationToken>())).ReturnsAsync(leaveRequest);
        var employeeRepo = new Mock<IEmployeeRepository>();
        employeeRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Employee?)null);

        var handler = new ApproveLeaveByManagerCommandHandler(leaveRequestRepo.Object, employeeRepo.Object, Mock.Of<IPublisher>());

        var act = () => handler.Handle(new ApproveLeaveByManagerCommand(leaveRequest.Id, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenCallerIsTheRequesterThemselves_ThrowsForbiddenActionException()
    {
        // Bad-data defense in depth: someone listed as their own manager
        // shouldn't be able to approve their own request either way.
        var employeeId = Guid.NewGuid();
        var employee = CreateEmployee(employeeId); // ManagerId == their own id
        var leaveRequest = CreateValidRequest(employeeId);

        var leaveRequestRepo = new Mock<ILeaveRequestRepository>();
        leaveRequestRepo.Setup(r => r.GetByIdAsync(leaveRequest.Id, It.IsAny<CancellationToken>())).ReturnsAsync(leaveRequest);
        var employeeRepo = new Mock<IEmployeeRepository>();
        employeeRepo.Setup(r => r.GetByIdAsync(employee.Id, It.IsAny<CancellationToken>())).ReturnsAsync(employee);

        var handler = new ApproveLeaveByManagerCommandHandler(leaveRequestRepo.Object, employeeRepo.Object, Mock.Of<IPublisher>());

        var act = () => handler.Handle(new ApproveLeaveByManagerCommand(leaveRequest.Id, employeeId), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenActionException>();
    }
}
