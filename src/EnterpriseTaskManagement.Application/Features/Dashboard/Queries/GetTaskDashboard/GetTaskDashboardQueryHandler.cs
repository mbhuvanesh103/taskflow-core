using EnterpriseTaskManagement.Application.Common.Models.Dashboard;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetDashboardSummary;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetTaskDashboard;

public sealed class GetTaskDashboardQueryHandler
    : IRequestHandler<GetTaskDashboardQuery, GetTaskDashboardResponse>
{
    private readonly DashboardReadService _dashboard;

    public GetTaskDashboardQueryHandler(DashboardReadService dashboard)
    {
        _dashboard = dashboard;
    }

    public async Task<GetTaskDashboardResponse> Handle(
        GetTaskDashboardQuery request,
        CancellationToken cancellationToken)
    {
        DashboardTaskMetrics metrics = await _dashboard.GetTaskMetricsAsync(
            request.Caller,
            cancellationToken);

        return new GetTaskDashboardResponse(
            metrics,
            ScopeLabel.For(request.Caller),
            DateTimeOffset.UtcNow);
    }
}
