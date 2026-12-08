using EnterpriseTaskManagement.API.Extensions;
using EnterpriseTaskManagement.Application.Features.Notifications.Queries.GetNotifications;

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

/// <summary>
/// Derived notifications for the signed-in caller. Never stored: every request
/// recomputes from current data, so a notification exists exactly as long as
/// the underlying condition does. The caller's task/project scope decides what
/// can appear (Admin all, Manager led projects, Employee own tasks).
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class NotificationsController : ControllerBase
{
    private readonly ISender _sender;

    public NotificationsController(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(GetNotificationsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GetNotificationsResponse>> GetNotifications(
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new GetNotificationsQuery(User.ToCallerContext()),
            cancellationToken));
}
