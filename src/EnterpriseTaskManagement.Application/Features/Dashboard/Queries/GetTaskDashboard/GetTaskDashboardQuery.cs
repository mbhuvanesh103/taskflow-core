using EnterpriseTaskManagement.Application.Common.Models.Dashboard;
using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetTaskDashboard;

public sealed record GetTaskDashboardQuery(CallerContext Caller)
    : IRequest<GetTaskDashboardResponse>;

public sealed record GetTaskDashboardResponse(
    DashboardTaskMetrics Tasks,
    string Scope,
    DateTimeOffset GeneratedAtUtc);
