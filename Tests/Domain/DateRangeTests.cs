using FluentAssertions;
using LeaveTrack.Domain.LeaveRequests;
using Xunit;

namespace LeaveTrack.Tests.Domain;

public class DateRangeTests
{
    [Fact]
    public void Create_WithEndBeforeStart_ThrowsArgumentException()
    {
        var act = () => DateRange.Create(new DateOnly(2026, 7, 10), new DateOnly(2026, 7, 5));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void TotalDays_IsInclusiveOfBothEndpoints()
    {
        var range = DateRange.Create(new DateOnly(2026, 7, 1), new DateOnly(2026, 7, 5));

        range.TotalDays.Should().Be(5);
    }

    [Fact]
    public void TotalDays_SingleDayRange_IsOne()
    {
        var range = DateRange.Create(new DateOnly(2026, 7, 1), new DateOnly(2026, 7, 1));

        range.TotalDays.Should().Be(1);
    }

    [Theory]
    [InlineData("2026-07-01", "2026-07-05", "2026-07-04", "2026-07-08", true)]  // overlaps at the tail
    [InlineData("2026-07-01", "2026-07-05", "2026-07-06", "2026-07-08", false)] // adjacent, no overlap
    [InlineData("2026-07-01", "2026-07-05", "2026-07-02", "2026-07-03", true)]  // fully contained
    public void OverlapsWith_DetectsOverlapCorrectly(
        string aStart, string aEnd, string bStart, string bEnd, bool expectedOverlap)
    {
        var a = DateRange.Create(DateOnly.Parse(aStart), DateOnly.Parse(aEnd));
        var b = DateRange.Create(DateOnly.Parse(bStart), DateOnly.Parse(bEnd));

        a.OverlapsWith(b).Should().Be(expectedOverlap);
    }
}
