using EnterpriseTaskManagement.Application.Common.Models.Dashboard;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Domain.Entities.Users;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetProjectDashboard;

public sealed class GetProjectDashboardQueryHandler
    : IRequestHandler<GetProjectDashboardQuery, GetProjectDashboardResponse>
{
    private readonly DashboardReadService _dashboard;

    public GetProjectDashboardQueryHandler(DashboardReadService dashboard)
    {
        _dashboard = dashboard;
    }

    public async Task<GetProjectDashboardResponse> Handle(
        GetProjectDashboardQuery request,
        CancellationToken cancellationToken)
    {
        DashboardProjectMetrics metrics = await _dashboard.GetProjectMetricsAsync(
            request.Caller,
            cancellationToken);

        string scope = request.Caller.Role == UserRole.Admin
            ? "Organization"
            : "ManagedProjects";

        return new GetProjectDashboardResponse(
            metrics,
            scope,
            DateTimeOffset.UtcNow);
    }
}
