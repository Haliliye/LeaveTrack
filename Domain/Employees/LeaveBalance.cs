using LeaveTrack.Domain.Common;

namespace LeaveTrack.Domain.Employees;

public sealed class LeaveBalance : ValueObject
{
    public int TotalAnnualDays { get; }
    public int UsedDays { get; }
    public int RemainingDays => TotalAnnualDays - UsedDays;

    private LeaveBalance(int totalAnnualDays, int usedDays)
    {
        TotalAnnualDays = totalAnnualDays;
        UsedDays = usedDays;
    }

    public static LeaveBalance Create(int totalAnnualDays, int usedDays = 0)
        => new(totalAnnualDays, usedDays);

    public LeaveBalance Deduct(int days) => new(TotalAnnualDays, UsedDays + days);

    public LeaveBalance Restore(int days) => new(TotalAnnualDays, Math.Max(0, UsedDays - days));

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return TotalAnnualDays;
        yield return UsedDays;
    }
}
