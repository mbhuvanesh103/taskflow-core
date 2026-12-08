using EnterpriseTaskManagement.Application.Common.Models.Dashboard;
using EnterpriseTaskManagement.Application.Common.Services;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetUserDashboard;

public sealed class GetUserDashboardQueryHandler
    : IRequestHandler<GetUserDashboardQuery, GetUserDashboardResponse>
{
    private readonly DashboardReadService _dashboard;

    public GetUserDashboardQueryHandler(DashboardReadService dashboard)
    {
        _dashboard = dashboard;
    }

    public async Task<GetUserDashboardResponse> Handle(
        GetUserDashboardQuery request,
        CancellationToken cancellationToken)
    {
        DashboardUserMetrics metrics = await _dashboard.GetUserMetricsAsync(
            request.Caller,
            cancellationToken);

        return new GetUserDashboardResponse(
            metrics,
            "Organization",
            DateTimeOffset.UtcNow);
    }
}
