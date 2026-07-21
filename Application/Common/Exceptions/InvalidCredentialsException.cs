namespace LeaveTrack.Application.Common.Exceptions;

/// <summary>Thrown on bad login credentials — mapped to 401 by the API's exception middleware.</summary>
public sealed class InvalidCredentialsException : Exception
{
    public InvalidCredentialsException() : base("Invalid email or password.") { }
}

/// <summary>
/// Thrown when an authenticated caller tries to act on a resource they
/// don't own or aren't scoped to (e.g. cancelling someone else's leave
/// request, or approving as a manager who isn't the employee's manager).
/// Distinct from "not logged in" (401) — this is "logged in, but not
/// allowed to do this specific thing" — mapped to 403.
/// </summary>
public sealed class ForbiddenActionException : Exception
{
    public ForbiddenActionException(string message) : base(message) { }
}

/// <summary>
/// Thrown when an update's expected version doesn't match what's stored
/// — someone else saved a change to the same aggregate in between load
/// and save. Mapped to 409 by the API's exception middleware, distinct
/// from DomainException (a business rule violation, not a race).
/// </summary>
public sealed class ConcurrencyException : Exception
{
    public ConcurrencyException(string message) : base(message) { }
}

/// <summary>Thrown when registering with an email that's already in use — mapped to 409.</summary>
public sealed class DuplicateEmailException : Exception
{
    public DuplicateEmailException(string email) : base($"An account with email '{email}' already exists.") { }
}
