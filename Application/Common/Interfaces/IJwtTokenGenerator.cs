using LeaveTrack.Domain.Employees;

namespace LeaveTrack.Application.Common.Interfaces;

/// <summary>Port over JWT issuance — Infrastructure knows about signing keys and claim encoding, Application doesn't.</summary>
public interface IJwtTokenGenerator
{
    string GenerateToken(Employee employee);
}
