using EnterpriseTaskManagement.API.Extensions;
using EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetDashboardSummary;
using EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetProjectDashboard;
using EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetTaskDashboard;
using EnterpriseTaskManagement.Application.Features.Dashboard.Queries.GetUserDashboard;

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

/// <summary>
/// Read-only dashboard counters. The server decides the scope from the token:
/// task figures for everyone, project figures for Admin/Manager, people figures
/// for Admin only. Sections outside the caller's scope are null in the summary
/// and return 403 on their dedicated endpoints.
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class DashboardController : ControllerBase
{
    private readonly ISender _sender;

    public DashboardController(ISender sender) => _sender = sender;

    [HttpGet("summary")]
    [ProducesResponseType(typeof(GetDashboardSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<GetDashboardSummaryResponse>> GetSummary(
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new GetDashboardSummaryQuery(User.ToCallerContext()),
            cancellationToken));

    [HttpGet("tasks")]
    [ProducesResponseType(typeof(GetTaskDashboardResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<GetTaskDashboardResponse>> GetTasks(
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new GetTaskDashboardQuery(User.ToCallerContext()),
            cancellationToken));

    [HttpGet("projects")]
    [Authorize(Policy = "ManagerOrAdmin")]
    [ProducesResponseType(typeof(GetProjectDashboardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GetProjectDashboardResponse>> GetProjects(
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new GetProjectDashboardQuery(User.ToCallerContext()),
            cancellationToken));

    [HttpGet("users")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(GetUserDashboardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GetUserDashboardResponse>> GetUsers(
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new GetUserDashboardQuery(User.ToCallerContext()),
            cancellationToken));
}
