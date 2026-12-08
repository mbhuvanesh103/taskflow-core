using EnterpriseTaskManagement.Application.Common.Models.Dashboard;
using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetUserDashboard;

public sealed record GetUserDashboardQuery(CallerContext Caller)
    : IRequest<GetUserDashboardResponse>;

public sealed record GetUserDashboardResponse(
    DashboardUserMetrics People,
    string Scope,
    DateTimeOffset GeneratedAtUtc);
