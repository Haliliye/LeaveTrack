using FluentAssertions;
using LeaveTrack.Domain.Employees;
using Xunit;

namespace LeaveTrack.Tests.Domain;

public class LeaveBalanceTests
{
    [Fact]
    public void Create_SetsRemainingDaysCorrectly()
    {
        var balance = LeaveBalance.Create(totalAnnualDays: 20, usedDays: 5);

        balance.RemainingDays.Should().Be(15);
    }

    [Fact]
    public void Deduct_ReducesRemainingDays()
    {
        var balance = LeaveBalance.Create(20).Deduct(4);

        balance.UsedDays.Should().Be(4);
        balance.RemainingDays.Should().Be(16);
    }

    [Fact]
    public void Restore_IncreasesRemainingDays()
    {
        var balance = LeaveBalance.Create(20, usedDays: 10).Restore(4);

        balance.UsedDays.Should().Be(6);
        balance.RemainingDays.Should().Be(14);
    }

    [Fact]
    public void Restore_NeverGoesBelowZeroUsedDays()
    {
        var balance = LeaveBalance.Create(20, usedDays: 2).Restore(10);

        balance.UsedDays.Should().Be(0);
    }
}
