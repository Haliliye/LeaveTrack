using LeaveTrack.Domain.Common;

namespace LeaveTrack.Domain.LeaveRequests;

public sealed class DateRange : ValueObject
{
    public DateOnly StartDate { get; }
    public DateOnly EndDate { get; }

    private DateRange(DateOnly startDate, DateOnly endDate)
    {
        StartDate = startDate;
        EndDate = endDate;
    }

    public static DateRange Create(DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate)
            throw new ArgumentException("End date cannot be before start date.");

        return new DateRange(startDate, endDate);
    }

    /// <summary>Inclusive working-day count. A real implementation would
    /// exclude weekends/public holidays via an injected calendar service.</summary>
    public int TotalDays => EndDate.DayNumber - StartDate.DayNumber + 1;

    public bool OverlapsWith(DateRange other)
    {
        return StartDate <= other.EndDate && other.StartDate <= EndDate;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return StartDate;
        yield return EndDate;
    }
}
