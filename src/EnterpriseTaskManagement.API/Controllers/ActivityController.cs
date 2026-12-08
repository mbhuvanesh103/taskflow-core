using EnterpriseTaskManagement.API.Extensions;
using EnterpriseTaskManagement.Application.Features.Activity.Queries.GetActivity;

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

/// <summary>
/// Audit activity feed: who created, changed, completed or removed what, derived
/// from the audit stamps the persistence layer writes on every commit. Crosses
/// every aggregate and includes soft-deleted rows, so it is Administrator-only
/// by policy — the backend boundary, never just the UI.
/// </summary>
[ApiController]
[Authorize(Policy = "AdminOnly")]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class ActivityController : ControllerBase
{
    private readonly ISender _sender;

    public ActivityController(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(GetActivityResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GetActivityResponse>> GetActivity(
        [FromQuery] string? entityType,
        [FromQuery] int? limit,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new GetActivityQuery(entityType, limit, User.ToCallerContext()),
            cancellationToken));
}
