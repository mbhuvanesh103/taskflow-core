using EnterpriseTaskManagement.API.Extensions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Features.Tasks.Commands.AssignTask;
using EnterpriseTaskManagement.Application.Features.Tasks.Commands.ChangeTaskStatus;
using EnterpriseTaskManagement.Application.Features.Tasks.Commands.CreateTask;
using EnterpriseTaskManagement.Application.Features.Tasks.Commands.DeleteTask;
using EnterpriseTaskManagement.Application.Features.Tasks.Commands.UpdateTask;
using EnterpriseTaskManagement.Application.Features.Tasks.Queries.GetAllTasks;
using EnterpriseTaskManagement.Application.Features.Tasks.Queries.GetTaskByPublicId;

using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

/// <summary>
/// Task workflow. Reads are scoped by the server (Admin all, Manager led
/// projects, Employee assigned tasks). Management writes are Manager/Admin; the
/// dedicated status endpoint is available to any authenticated role so an
/// Employee can move their own assigned task, and the use case enforces that.
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class TasksController : ControllerBase
{
    private readonly ISender _sender;

    public TasksController(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(GetAllTasksResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GetAllTasksResponse>> GetAllTasks(
        [FromQuery] string? search,
        [FromQuery] TaskItemStatus? status,
        [FromQuery] TaskPriority? priority,
        [FromQuery] Guid? projectId,
        [FromQuery] Guid? assignedUserId,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new GetAllTasksQuery(search, status, priority, projectId, assignedUserId, User.ToCallerContext()),
            cancellationToken));

    [HttpGet("{publicId}")]
    [ProducesResponseType(typeof(TaskSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskSummary>> GetTaskByPublicId(
        string publicId,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new GetTaskByPublicIdQuery(publicId, User.ToCallerContext()),
            cancellationToken));

    [HttpPost]
    [Authorize(Policy = "ManagerOrAdmin")]
    [ProducesResponseType(typeof(TaskSummary), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskSummary>> CreateTask(
        [FromBody] CreateTaskCommand command,
        CancellationToken cancellationToken)
    {
        TaskSummary created = await _sender.Send(
            command with { Caller = User.ToCallerContext() },
            cancellationToken);

        return CreatedAtAction(
            nameof(GetTaskByPublicId),
            new { publicId = created.PublicId },
            created);
    }

    [HttpPut("{publicId}")]
    [Authorize(Policy = "ManagerOrAdmin")]
    [ProducesResponseType(typeof(TaskSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskSummary>> UpdateTask(
        string publicId,
        [FromBody] UpdateTaskCommand command,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            command with { PublicId = publicId, Caller = User.ToCallerContext() },
            cancellationToken));

    [HttpPut("{publicId}/assignee")]
    [Authorize(Policy = "ManagerOrAdmin")]
    [ProducesResponseType(typeof(TaskSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskSummary>> AssignTask(
        string publicId,
        [FromBody] AssignTaskCommand command,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            command with { PublicId = publicId, Caller = User.ToCallerContext() },
            cancellationToken));

    [HttpPut("{publicId}/status")]
    [ProducesResponseType(typeof(TaskSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskSummary>> ChangeTaskStatus(
        string publicId,
        [FromBody] ChangeTaskStatusCommand command,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            command with { PublicId = publicId, Caller = User.ToCallerContext() },
            cancellationToken));

    [HttpDelete("{publicId}")]
    [Authorize(Policy = "ManagerOrAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTask(
        string publicId,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new DeleteTaskCommand(
                publicId,
                User.GetAuditName(),
                User.ToCallerContext()),
            cancellationToken);

        return NoContent();
    }
}
