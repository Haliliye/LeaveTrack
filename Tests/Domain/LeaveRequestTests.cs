using FluentAssertions;
using LeaveTrack.Domain.Exceptions;
using LeaveTrack.Domain.LeaveRequests;
using LeaveTrack.Domain.LeaveRequests.Events;
using Xunit;

namespace LeaveTrack.Tests.Domain;

public class LeaveRequestTests
{
    private static DateRange FiveWeekdaysFromToday() =>
        DateRange.Create(
            DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(1)),
            DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(5)));

    [Fact]
    public void Create_WithSufficientBalanceAndNoOverlap_Succeeds()
    {
        var period = FiveWeekdaysFromToday();

        var request = LeaveRequest.Create(
            employeeId: Guid.NewGuid(),
            period: period,
            type: LeaveType.Annual,
            availableBalanceDays: 10,
            hasOverlappingRequest: false);

        request.Status.Should().Be(LeaveRequestStatus.PendingManagerApproval);
        request.DomainEvents.Should().ContainSingle(e => e is LeaveRequestedEvent);
    }

    [Fact]
    public void Create_WhenRequesterHasNoManager_StartsAtPendingHrApprovalDirectly()
    {
        // A Manager or HR account with no manager of their own on file —
        // their request must skip the Manager stage entirely, or it would
        // be stranded forever with nobody assigned to review it.
        var period = FiveWeekdaysFromToday();

        var request = LeaveRequest.Create(
            employeeId: Guid.NewGuid(),
            period: period,
            type: LeaveType.Annual,
            availableBalanceDays: 10,
            hasOverlappingRequest: false,
            requesterHasManager: false);

        request.Status.Should().Be(LeaveRequestStatus.PendingHrApproval);
    }

    [Fact]
    public void Create_WithInsufficientBalance_ThrowsDomainException()
    {
        var period = FiveWeekdaysFromToday(); // 5 days requested

        var act = () => LeaveRequest.Create(
            Guid.NewGuid(), period, LeaveType.Annual, availableBalanceDays: 2, hasOverlappingRequest: false);

        act.Should().Throw<InsufficientLeaveBalanceException>();
    }

    [Fact]
    public void Create_WithOverlappingRequest_ThrowsDomainException()
    {
        var period = FiveWeekdaysFromToday();

        var act = () => LeaveRequest.Create(
            Guid.NewGuid(), period, LeaveType.Annual, availableBalanceDays: 10, hasOverlappingRequest: true);

        act.Should().Throw<OverlappingLeaveRequestException>();
    }

    [Fact]
    public void Create_Unpaid_IgnoresBalanceCheck()
    {
        var period = FiveWeekdaysFromToday();

        var act = () => LeaveRequest.Create(
            Guid.NewGuid(), period, LeaveType.Unpaid, availableBalanceDays: 0, hasOverlappingRequest: false);

        act.Should().NotThrow();
    }

    [Fact]
    public void ApproveByManager_FromPendingManagerApproval_MovesToHrStage()
    {
        var request = CreateValidRequest();
        var managerId = Guid.NewGuid();

        request.ApproveByManager(managerId);

        request.Status.Should().Be(LeaveRequestStatus.PendingHrApproval);
        request.ApprovingManagerId.Should().Be(managerId);
    }

    [Fact]
    public void ApproveByHr_WithoutManagerApprovalFirst_ThrowsInvalidTransition()
    {
        var request = CreateValidRequest(); // still PendingManagerApproval

        var act = () => request.ApproveByHr(Guid.NewGuid());

        act.Should().Throw<InvalidLeaveStatusTransitionException>();
    }

    [Fact]
    public void Cancel_AfterApproval_RaisesEventIndicatingBalanceMustBeRestored()
    {
        var request = CreateValidRequest();
        request.ApproveByManager(Guid.NewGuid());
        request.ApproveByHr(Guid.NewGuid());
        request.ClearDomainEvents();

        request.Cancel();

        var cancelledEvent = request.DomainEvents.OfType<LeaveCancelledEvent>().Single();
        cancelledEvent.BalanceWasDeducted.Should().BeTrue();
    }

    [Fact]
    public void Cancel_AfterApproval_ForSickLeave_DoesNotClaimBalanceWasDeducted()
    {
        // Sick leave never draws down the annual balance (M2), so
        // cancelling an approved sick request has nothing to restore —
        // even though it reached Approved, same as an Annual request would.
        var request = LeaveRequest.Create(
            Guid.NewGuid(), FiveWeekdaysFromToday(), LeaveType.Sick, availableBalanceDays: 10, hasOverlappingRequest: false);
        request.ApproveByManager(Guid.NewGuid());
        request.ApproveByHr(Guid.NewGuid());
        request.ClearDomainEvents();

        request.Cancel();

        var cancelledEvent = request.DomainEvents.OfType<LeaveCancelledEvent>().Single();
        cancelledEvent.BalanceWasDeducted.Should().BeFalse();
    }

    [Fact]
    public void Cancel_AlreadyCancelled_ThrowsInvalidTransition()
    {
        var request = CreateValidRequest();
        request.Cancel();

        var act = () => request.Cancel();

        act.Should().Throw<InvalidLeaveStatusTransitionException>();
    }

    [Fact]
    public void Cancel_ApprovedAndAlreadyStarted_ThrowsDomainException()
    {
        var request = LeaveRequest.Create(
            Guid.NewGuid(),
            DateRange.Create(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1))),
            LeaveType.Annual, 10, false);
        request.ApproveByManager(Guid.NewGuid());
        request.ApproveByHr(Guid.NewGuid());

        var act = () => request.Cancel();

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Cancel_ApprovedButNotYetStarted_Succeeds()
    {
        var request = CreateValidRequest(); // starts tomorrow, per FiveWeekdaysFromToday
        request.ApproveByManager(Guid.NewGuid());
        request.ApproveByHr(Guid.NewGuid());

        var act = () => request.Cancel();

        act.Should().NotThrow();
    }

    private static LeaveRequest CreateValidRequest() =>
        LeaveRequest.Create(Guid.NewGuid(), FiveWeekdaysFromToday(), LeaveType.Annual, 10, false);
}
