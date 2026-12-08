using EnterpriseTaskManagement.Application.Common.Models.Dashboard;
using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetProjectDashboard;

public sealed record GetProjectDashboardQuery(CallerContext Caller)
    : IRequest<GetProjectDashboardResponse>;

public sealed record GetProjectDashboardResponse(
    DashboardProjectMetrics Projects,
    string Scope,
    DateTimeOffset GeneratedAtUtc);
