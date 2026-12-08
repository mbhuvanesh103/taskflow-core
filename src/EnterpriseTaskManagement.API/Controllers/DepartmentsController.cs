using EnterpriseTaskManagement.API.Extensions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Features.Departments.Commands.CreateDepartment;
using EnterpriseTaskManagement.Application.Features.Departments.Commands.DeleteDepartment;
using EnterpriseTaskManagement.Application.Features.Departments.Commands.UpdateDepartment;
using EnterpriseTaskManagement.Application.Features.Departments.Queries.GetAllDepartments;
using EnterpriseTaskManagement.Application.Features.Departments.Queries.GetDepartmentByPublicId;

using MediatR;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

/// <summary>
/// Department management. Any authenticated role may read; every write is
/// Admin-only.
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class DepartmentsController : ControllerBase
{
    private readonly ISender _sender;

    public DepartmentsController(ISender sender) => _sender = sender;

    [HttpGet]
    [ProducesResponseType(typeof(GetAllDepartmentsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GetAllDepartmentsResponse>> GetAllDepartments(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(
            new GetAllDepartmentsQuery(search, isActive),
            cancellationToken));

    [HttpGet("{publicId}")]
    [ProducesResponseType(typeof(DepartmentDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DepartmentDetail>> GetDepartmentByPublicId(
        string publicId,
        CancellationToken cancellationToken) =>
        Ok(await _sender.Send(new GetDepartmentByPublicIdQuery(publicId), cancellationToken));

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(DepartmentSummary), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DepartmentSummary>> CreateDepartment(
        [FromBody] CreateDepartmentCommand command,
        CancellationToken cancellationToken)
    {
        var created = await _sender.Send(command, cancellationToken);

        return CreatedAtAction(
            nameof(GetDepartmentByPublicId),
            new { publicId = created.PublicId },
            created);
    }

    [HttpPut("{publicId}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(DepartmentSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DepartmentSummary>> UpdateDepartment(
        string publicId,
        [FromBody] UpdateDepartmentCommand command,
        CancellationToken cancellationToken)
    {
        // The URL is the single source of truth for the resource identity. The
        // frontend deliberately omits PublicId from the update body, so the
        // route value is injected before the command reaches the use case.
        return Ok(await _sender.Send(
            command with { PublicId = publicId },
            cancellationToken));
    }

    [HttpDelete("{publicId}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteDepartment(
        string publicId,
        CancellationToken cancellationToken)
    {
        var deletedBy = User.GetAuditName();

        await _sender.Send(new DeleteDepartmentCommand(publicId, deletedBy), cancellationToken);

        return NoContent();
    }
}
