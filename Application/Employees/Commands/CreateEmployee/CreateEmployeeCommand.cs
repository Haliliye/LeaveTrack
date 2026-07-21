using LeaveTrack.Domain.Employees;
using MediatR;

namespace LeaveTrack.Application.Employees.Commands.CreateEmployee;

/// <summary>
/// Doubles as "register an account" — this employee record IS the login
/// identity (Email + PasswordHash + Role live on the same aggregate). A
/// larger system would likely separate the HR record from the auth
/// identity, but for this project's scope one aggregate serves both.
/// </summary>
public sealed record CreateEmployeeCommand(
    string FullName,
    string Email,
    string Password,
    string Department,
    Guid? ManagerId,
    int AnnualLeaveDays,
    EmployeeRole Role) : IRequest<Guid>;
