using EnterpriseTaskManagement.Application.Common.Models.Dashboard;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Domain.Entities.Users;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetDashboardSummary;

public sealed class GetDashboardSummaryQueryHandler
    : IRequestHandler<GetDashboardSummaryQuery, GetDashboardSummaryResponse>
{
    private readonly DashboardReadService _dashboard;

    public GetDashboardSummaryQueryHandler(DashboardReadService dashboard)
    {
        _dashboard = dashboard;
    }

    public async Task<GetDashboardSummaryResponse> Handle(
        GetDashboardSummaryQuery request,
        CancellationToken cancellationToken)
    {
        DashboardSummary summary = await _dashboard.GetSummaryAsync(
            request.Caller,
            cancellationToken);

        return new GetDashboardSummaryResponse(
            summary,
            ScopeLabel.For(request.Caller),
            DateTimeOffset.UtcNow);
    }
}

internal static class ScopeLabel
{
    public static string For(CallerContext caller) => caller.Role switch
    {
        UserRole.Admin => "Organization",
        UserRole.Manager => "ManagedProjects",
        _ => "AssignedTasks",
    };
}
