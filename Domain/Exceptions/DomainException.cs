namespace LeaveTrack.Domain.Exceptions;

/// <summary>
/// Thrown when a domain invariant (a business rule the aggregate must always
/// satisfy) would be violated. This is distinct from validation errors
/// (malformed input), which belong in the Application layer.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}

public class InsufficientLeaveBalanceException : DomainException
{
    public InsufficientLeaveBalanceException(int requestedDays, int availableDays)
        : base($"Cannot request {requestedDays} day(s) of leave: only {availableDays} day(s) available.") { }
}

public class OverlappingLeaveRequestException : DomainException
{
    public OverlappingLeaveRequestException()
        : base("An overlapping leave request already exists for this date range.") { }
}

public class InvalidLeaveStatusTransitionException : DomainException
{
    public InvalidLeaveStatusTransitionException(string from, string to)
        : base($"Cannot transition leave request from '{from}' to '{to}'.") { }
}
