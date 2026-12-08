using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Projects;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;

public sealed class UpdateProjectCommandHandler
    : IRequestHandler<UpdateProjectCommand, ProjectSummary>
{
    private readonly IProjectRepository _projects;
    private readonly IDepartmentRepository _departments;
    private readonly IUserRepository _users;

    public UpdateProjectCommandHandler(
        IProjectRepository projects,
        IDepartmentRepository departments,
        IUserRepository users)
    {
        _projects = projects;
        _departments = departments;
        _users = users;
    }

    public async Task<ProjectSummary> Handle(
        UpdateProjectCommand request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(request.PublicId, out Guid publicId) || publicId == Guid.Empty)
        {
            throw NotFoundException.For("Project", request.PublicId, "public identifier");
        }

        Project? project = await _projects.GetByPublicIdAsync(publicId, cancellationToken);

        if (project is null)
        {
            throw NotFoundException.For("Project", request.PublicId, "public identifier");
        }

        CallerContext caller = request.Caller;

        if (!caller.IsAdmin)
        {
            if (!caller.IsManager || !project.IsManagedBy(caller.PublicId))
            {
                throw new ForbiddenAccessException(
                    "A manager may only change projects they lead.");
            }
        }

        ProjectStatus status = EnumValue.Parse<ProjectStatus>(request.Status, "Project status");

        // The domain treats Completed and Cancelled as terminal: their status
        // can never change again. A plain property update would bypass that
        // rule, so the use case enforces it first and surfaces it as a conflict.
        if (project.Status != status && !project.IsOpen)
        {
            throw new ConflictException(
                $"Project '{project.Code}' is {project.Status} and its status can no longer change.");
        }

        // A Manager can never hand a project to somebody else; only an Admin can
        // reassign the manager. The manager is always the caller otherwise.
        Guid managerId = caller.IsAdmin ? request.ManagerId : project.ManagerId;

        if (!await _departments.ExistsAsync(request.DepartmentId, cancellationToken))
        {
            throw NotFoundException.For("Department", request.DepartmentId, "public identifier");
        }

        if (await _users.GetByPublicIdAsync(managerId.ToString("N"), cancellationToken) is null)
        {
            throw NotFoundException.For("User", managerId, "public identifier");
        }

        string code = (request.Code ?? string.Empty).Trim().ToUpperInvariant();

        if (await _projects.CodeExistsAsync(code, publicId, cancellationToken))
        {
            throw ConflictException.Duplicate("Project", "code", code);
        }

        project.Update(
            request.Name,
            code,
            request.Description,
            request.DepartmentId,
            managerId,
            status,
            request.StartDateUtc ?? project.StartDateUtc,
            request.TargetEndDateUtc);

        await _projects.SaveChangesAsync(cancellationToken);

        return ProjectSummary.FromProject(project);
    }
}
