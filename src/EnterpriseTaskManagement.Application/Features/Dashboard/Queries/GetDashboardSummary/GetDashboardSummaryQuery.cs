using EnterpriseTaskManagement.Application.Common.Models.Dashboard;
using EnterpriseTaskManagement.Application.Common.Security;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetDashboardSummary;

public sealed record GetDashboardSummaryQuery(CallerContext Caller)
    : IRequest<GetDashboardSummaryResponse>;

public sealed record GetDashboardSummaryResponse(
    DashboardSummary Summary,
    string Scope,
    DateTimeOffset GeneratedAtUtc);
