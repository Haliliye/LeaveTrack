using LeaveTrack.Application.Common.Interfaces;
using LeaveTrack.Domain.Employees;
using Microsoft.AspNetCore.Identity;

namespace LeaveTrack.Infrastructure.Auth;

/// <summary>
/// Wraps ASP.NET Core Identity's battle-tested PasswordHasher (PBKDF2 with
/// a random salt per password) rather than rolling our own hashing —
/// there's no good reason to reimplement this, even in a demo project.
/// </summary>
public sealed class PasswordHasherAdapter : IPasswordHasher
{
    private readonly PasswordHasher<Employee> _hasher = new();

    public string Hash(string plainTextPassword)
        => _hasher.HashPassword(null!, plainTextPassword);

    public bool Verify(string plainTextPassword, string hash)
    {
        var result = _hasher.VerifyHashedPassword(null!, hash, plainTextPassword);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
