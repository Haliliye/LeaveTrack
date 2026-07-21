using FluentAssertions;
using LeaveTrack.Application.Common.Exceptions;
using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Application.LeaveRequests.Commands.RejectLeaveRequest;
using LeaveTrack.Domain.Employees;
using LeaveTrack.Domain.LeaveRequests;
using MediatR;
using Moq;
using Xunit;

namespace LeaveTrack.Tests.Application.LeaveRequests.Commands;

/// <summary>
/// Covers H3: which reject-scope check applies depends on which stage the
/// request is currently in — Manager stage requires the assigned manager,
/// HR stage requires the Hr role.
/// </summary>
public class RejectLeaveRequestCommandHandlerTests
{
    private static LeaveRequest CreateAtManagerStage(Guid employeeId) =>
        LeaveRequest.Create(
            employeeId,
            DateRange.Create(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3))),
            LeaveType.Annual,
            availableBalanceDays: 10,
            hasOverlappingRequest: false);

    private static LeaveRequest CreateAtHrStage(Guid employeeId)
    {
        var request = CreateAtManagerStage(employeeId);
        request.ApproveByManager(Guid.NewGuid());
        return request;
    }

    private static Employee CreateEmployee(Guid managerId) =>
        Employee.Create("Test Employee", "employee@test.com", "Engineering", managerId, 20, EmployeeRole.Employee, "hash");

    private static (Mock<ILeaveRequestRepository> leaveRequestRepo, Mock<IEmployeeRepository> employeeRepo, RejectLeaveRequestCommandHandler handler)
        BuildHandler(LeaveRequest leaveRequest, Employee employee)
    {
        var leaveRequestRepo = new Mock<ILeaveRequestRepository>();
        leaveRequestRepo.Setup(r => r.GetByIdAsync(leaveRequest.Id, It.IsAny<CancellationToken>())).ReturnsAsync(leaveRequest);
        var employeeRepo = new Mock<IEmployeeRepository>();
        employeeRepo.Setup(r => r.GetByIdAsync(employee.Id, It.IsAny<CancellationToken>())).ReturnsAsync(employee);

        var handler = new RejectLeaveRequestCommandHandler(leaveRequestRepo.Object, employeeRepo.Object, Mock.Of<IPublisher>());
        return (leaveRequestRepo, employeeRepo, handler);
    }

    [Fact]
    public async Task Handle_AtManagerStage_AssignedManagerWithManagerRole_RejectsSuccessfully()
    {
        var managerId = Guid.NewGuid();
        var employee = CreateEmployee(managerId);
        var leaveRequest = CreateAtManagerStage(employee.Id);
        var (repo, _, handler) = BuildHandler(leaveRequest, employee);

        var act = () => handler.Handle(
            new RejectLeaveRequestCommand(leaveRequest.Id, managerId, "Manager", "Not enough coverage"), CancellationToken.None);

        await act.Should().NotThrowAsync();
        repo.Verify(r => r.UpdateAsync(It.Is<LeaveRequest>(x => x.Status == LeaveRequestStatus.Rejected), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_AtManagerStage_WrongManager_ThrowsForbidden()
    {
        var realManagerId = Guid.NewGuid();
        var otherManagerId = Guid.NewGuid();
        var employee = CreateEmployee(realManagerId);
        var leaveRequest = CreateAtManagerStage(employee.Id);
        var (_, _, handler) = BuildHandler(leaveRequest, employee);

        var act = () => handler.Handle(
            new RejectLeaveRequestCommand(leaveRequest.Id, otherManagerId, "Manager", "Not my report"), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenActionException>();
    }

    [Fact]
    public async Task Handle_AtManagerStage_CallerRoleIsHr_ThrowsForbidden()
    {
        // An Hr-role account trying to reject a request that's still only
        // pending the MANAGER's decision — even a real Hr user shouldn't
        // be able to jump the queue at this stage.
        var managerId = Guid.NewGuid();
        var employee = CreateEmployee(managerId);
        var leaveRequest = CreateAtManagerStage(employee.Id);
        var (_, _, handler) = BuildHandler(leaveRequest, employee);

        var act = () => handler.Handle(
            new RejectLeaveRequestCommand(leaveRequest.Id, Guid.NewGuid(), "Hr", "Too early"), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenActionException>();
    }

    [Fact]
    public async Task Handle_AtHrStage_CallerRoleIsHr_RejectsSuccessfully()
    {
        var managerId = Guid.NewGuid();
        var employee = CreateEmployee(managerId);
        var leaveRequest = CreateAtHrStage(employee.Id);
        var (repo, _, handler) = BuildHandler(leaveRequest, employee);

        var act = () => handler.Handle(
            new RejectLeaveRequestCommand(leaveRequest.Id, Guid.NewGuid(), "Hr", "Policy violation"), CancellationToken.None);

        await act.Should().NotThrowAsync();
        repo.Verify(r => r.UpdateAsync(It.Is<LeaveRequest>(x => x.Status == LeaveRequestStatus.Rejected), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_AtHrStage_CallerRoleIsManager_ThrowsForbidden()
    {
        // The assigned manager already had their turn — once it's at HR,
        // even the correct manager can no longer reject it.
        var managerId = Guid.NewGuid();
        var employee = CreateEmployee(managerId);
        var leaveRequest = CreateAtHrStage(employee.Id);
        var (_, _, handler) = BuildHandler(leaveRequest, employee);

        var act = () => handler.Handle(
            new RejectLeaveRequestCommand(leaveRequest.Id, managerId, "Manager", "Changed my mind"), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenActionException>();
    }
}
