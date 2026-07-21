namespace LeaveTrack.Application.Common.Interfaces;

/// <summary>
/// Port over password hashing. The domain never handles plaintext or
/// verification logic directly — Employee just stores whatever hash this
/// produces. Infrastructure provides the actual implementation.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string plainTextPassword);

    /// <returns>true if the plaintext matches the stored hash.</returns>
    bool Verify(string plainTextPassword, string hash);
}
