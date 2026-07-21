using LeaveTrack.Domain.Common;

namespace LeaveTrack.Domain.Employees;

public sealed class Employee : AggregateRoot
{
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public Guid? ManagerId { get; private set; }
    public string Department { get; private set; } = string.Empty;
    public LeaveBalance Balance { get; private set; } = LeaveBalance.Create(0);
    public EmployeeRole Role { get; private set; }

    /// <summary>
    /// A hash, never the plaintext password. Produced by IPasswordHasher
    /// (Infrastructure) — the domain never sees or compares raw passwords.
    /// </summary>
    public string PasswordHash { get; private set; } = string.Empty;

    private Employee() { }

    private Employee(
        Guid id, string fullName, string email, string department,
        Guid? managerId, LeaveBalance balance, EmployeeRole role, string passwordHash)
        : base(id)
    {
        FullName = fullName;
        Email = email;
        Department = department;
        ManagerId = managerId;
        Balance = balance;
        Role = role;
        PasswordHash = passwordHash;
    }

    public static Employee Create(
        string fullName, string email, string department, Guid? managerId,
        int annualLeaveDays, EmployeeRole role, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Full name is required.", nameof(fullName));

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.", nameof(email));

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));

        return new Employee(
            Guid.NewGuid(), fullName, email, department, managerId,
            LeaveBalance.Create(annualLeaveDays), role, passwordHash);
    }

    /// <summary>Called by the LeaveApprovedByHrEvent handler / a domain
    /// service, not directly from Application code, to keep the balance
    /// mutation co-located with the aggregate that owns the invariant.</summary>
    public void DeductBalance(int days) => Balance = Balance.Deduct(days);

    public void RestoreBalance(int days) => Balance = Balance.Restore(days);

    /// <summary>
    /// HR-only in practice (enforced by [Authorize(Roles = "Hr")] at the
    /// API layer, see EmployeesController) — changes the annual
    /// entitlement without touching days already used this cycle.
    /// </summary>
    public void SetAnnualEntitlement(int totalAnnualDays) =>
        Balance = LeaveBalance.Create(totalAnnualDays, Balance.UsedDays);
}
