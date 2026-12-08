using EnterpriseTaskManagement.API.Extensions;
using EnterpriseTaskManagement.Application.Features.Users.Commands.CreateUser;
using EnterpriseTaskManagement.Application.Features.Users.Commands.DeleteUser;
using EnterpriseTaskManagement.Application.Features.Users.Commands.UpdateUser;
using EnterpriseTaskManagement.Application.Features.Users.Queries.GetAllUsers;
using EnterpriseTaskManagement.Application.Features.Users.Queries.GetUserByPublicId;
using EnterpriseTaskManagement.Domain.Entities.Users;

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

/// <summary>
/// User management. Reads are limited to Manager/Admin; every write is
/// Admin-only. Internal database ids never appear in a response, and the
/// password hash is never part of a read model. The caller identity is derived
/// from the validated token and injected into the command, so a client cannot
/// claim a role or an actor.
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class UsersController : ControllerBase
{
    private readonly ISender _sender;

    public UsersController(ISender sender) => _sender = sender;

    [HttpGet]
    [Authorize(Policy = "ManagerOrAdmin")]
    [ProducesResponseType(typeof(GetAllUsersResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GetAllUsersResponse>> GetAllUsers(
        [FromQuery] Guid? departmentId,
        [FromQuery] string? search,
        [FromQuery] UserRole? role,
        [FromQuery] bool? isActive,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new GetAllUsersQuery(departmentId, search, role, isActive),
            cancellationToken));

    [HttpGet("{publicId}")]
    [Authorize(Policy = "ManagerOrAdmin")]
    [ProducesResponseType(typeof(Application.Common.Models.UserSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Application.Common.Models.UserSummary>> GetUserByPublicId(
        string publicId,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(new GetUserByPublicIdQuery(publicId), cancellationToken));

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(Application.Common.Models.UserSummary), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Application.Common.Models.UserSummary>> CreateUser(
        [FromBody] CreateUserCommand command,
        CancellationToken cancellationToken)
    {
        var created = await _sender.Send(
            command with { Caller = User.ToCallerContext() },
            cancellationToken);

        return CreatedAtAction(
            nameof(GetUserByPublicId),
            new { publicId = created.PublicId },
            created);
    }

    [HttpPut("{publicId}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(Application.Common.Models.UserSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Application.Common.Models.UserSummary>> UpdateUser(
        string publicId,
        [FromBody] UpdateUserCommand command,
        CancellationToken cancellationToken)
    {
        // The URL is the single source of truth for the resource identity. The
        // frontend deliberately omits PublicId from the update body, so the
        // route value is injected before the command reaches the use case.
        return Ok(await _sender.Send(
            command with
            {
                PublicId = publicId,
                Caller = User.ToCallerContext(),
            },
            cancellationToken));
    }

    [HttpDelete("{publicId}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUser(
        string publicId,
        CancellationToken cancellationToken)
    {
        var deletedBy = User.GetAuditName();

        await _sender.Send(
            new DeleteUserCommand(publicId, deletedBy, User.ToCallerContext()),
            cancellationToken);

        return NoContent();
    }
}
