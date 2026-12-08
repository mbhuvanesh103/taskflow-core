using EnterpriseTaskManagement.API.Extensions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.DeleteProject;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.GetAllProjects;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.GetProjectByPublicId;
using EnterpriseTaskManagement.Domain.Entities.Projects;

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

/// <summary>
/// Project portfolio. Every authenticated role may read; writes are
/// Manager/Admin and the use cases additionally enforce that a Manager may only
/// change the projects they lead.
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class ProjectsController : ControllerBase
{
    private readonly ISender _sender;

    public ProjectsController(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(GetAllProjectsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GetAllProjectsResponse>> GetAllProjects(
        [FromQuery] string? search,
        [FromQuery] ProjectStatus? status,
        [FromQuery] Guid? departmentId,
        [FromQuery] Guid? managerId,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new GetAllProjectsQuery(search, status, departmentId, managerId),
            cancellationToken));

    [HttpGet("{publicId}")]
    [ProducesResponseType(typeof(ProjectDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDetail>> GetProjectByPublicId(
        string publicId,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(new GetProjectByPublicIdQuery(publicId), cancellationToken));

    [HttpPost]
    [Authorize(Policy = "ManagerOrAdmin")]
    [ProducesResponseType(typeof(ProjectSummary), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProjectSummary>> CreateProject(
        [FromBody] CreateProjectCommand command,
        CancellationToken cancellationToken)
    {
        ProjectSummary created = await _sender.Send(
            command with { Caller = User.ToCallerContext() },
            cancellationToken);

        return CreatedAtAction(
            nameof(GetProjectByPublicId),
            new { publicId = created.PublicId },
            created);
    }

    [HttpPut("{publicId}")]
    [Authorize(Policy = "ManagerOrAdmin")]
    [ProducesResponseType(typeof(ProjectSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProjectSummary>> UpdateProject(
        string publicId,
        [FromBody] UpdateProjectCommand command,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            command with { PublicId = publicId, Caller = User.ToCallerContext() },
            cancellationToken));

    [HttpDelete("{publicId}")]
    [Authorize(Policy = "ManagerOrAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProject(
        string publicId,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new DeleteProjectCommand(
                publicId,
                User.GetAuditName(),
                User.ToCallerContext()),
            cancellationToken);

        return NoContent();
    }
}
