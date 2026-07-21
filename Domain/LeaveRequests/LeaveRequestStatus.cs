namespace LeaveTrack.Domain.LeaveRequests;

public enum LeaveRequestStatus
{
    PendingManagerApproval = 0,
    PendingHrApproval = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}

public enum LeaveType
{
    Annual = 0,
    Sick = 1,
    Unpaid = 2,
    Bereavement = 3
}
