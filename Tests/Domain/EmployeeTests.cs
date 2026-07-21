using FluentAssertions;
using LeaveTrack.Domain.Employees;
using Xunit;

namespace LeaveTrack.Tests.Domain;

public class EmployeeTests
{
    [Fact]
    public void Create_WithValidData_Succeeds()
    {
        var employee = Employee.Create(
            "Ada Lovelace", "ada@example.com", "Engineering", Guid.NewGuid(), 20, EmployeeRole.Employee, "hash");

        employee.FullName.Should().Be("Ada Lovelace");
        employee.Balance.RemainingDays.Should().Be(20);
        employee.Role.Should().Be(EmployeeRole.Employee);
    }

    [Fact]
    public void Create_WithEmptyFullName_ThrowsArgumentException()
    {
        var act = () => Employee.Create("", "ada@example.com", "Engineering", null, 20, EmployeeRole.Employee, "hash");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithEmptyEmail_ThrowsArgumentException()
    {
        var act = () => Employee.Create("Ada Lovelace", "", "Engineering", null, 20, EmployeeRole.Employee, "hash");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithEmptyPasswordHash_ThrowsArgumentException()
    {
        var act = () => Employee.Create("Ada Lovelace", "ada@example.com", "Engineering", null, 20, EmployeeRole.Employee, "");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void DeductBalance_ReducesRemainingDays()
    {
        var employee = Employee.Create("Ada Lovelace", "ada@example.com", "Engineering", null, 20, EmployeeRole.Employee, "hash");

        employee.DeductBalance(5);

        employee.Balance.RemainingDays.Should().Be(15);
    }

    [Fact]
    public void RestoreBalance_IncreasesRemainingDays()
    {
        var employee = Employee.Create("Ada Lovelace", "ada@example.com", "Engineering", null, 20, EmployeeRole.Employee, "hash");
        employee.DeductBalance(10);

        employee.RestoreBalance(4);

        employee.Balance.RemainingDays.Should().Be(14);
    }
}
