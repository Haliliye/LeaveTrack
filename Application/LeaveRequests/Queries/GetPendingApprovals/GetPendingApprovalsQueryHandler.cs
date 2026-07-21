using LeaveTrack.Application.Common.Interfaces;
using MediatR;

namespace LeaveTrack.Application.LeaveRequests.Queries.GetPendingApprovals;

public sealed class GetPendingApprovalsQueryHandler
    : IRequestHandler<GetPendingApprovalsQuery, PagedResult<PendingApprovalDto>>
{
    private readonly IPendingApprovalsReadStore _readStore;

    public GetPendingApprovalsQueryHandler(IPendingApprovalsReadStore readStore)
    {
        _readStore = readStore;
    }

    public Task<PagedResult<PendingApprovalDto>> Handle(GetPendingApprovalsQuery request, CancellationToken cancellationToken)
        => _readStore.GetForApproverAsync(request.ApproverId, request.Stage, request.Page, request.PageSize, cancellationToken);
}
