using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Projects;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;

public sealed class CreateProjectCommandHandler
    : IRequestHandler<CreateProjectCommand, ProjectSummary>
{
    private readonly IProjectRepository _projects;
    private readonly IDepartmentRepository _departments;
    private readonly IUserRepository _users;

    public CreateProjectCommandHandler(
        IProjectRepository projects,
        IDepartmentRepository departments,
        IUserRepository users)
    {
        _projects = projects;
        _departments = departments;
        _users = users;
    }

    public async Task<ProjectSummary> Handle(
        CreateProjectCommand request,
        CancellationToken cancellationToken)
    {
        CallerContext caller = request.Caller;

        if (!caller.IsAdmin && !caller.IsManager)
        {
            throw new ForbiddenAccessException("Only an admin or a manager may create a project.");
        }

        // A Manager always leads the projects they create, whatever the body says.
        Guid managerId = caller.IsManager ? caller.PublicId : request.ManagerId;

        if (!await _departments.ExistsAsync(request.DepartmentId, cancellationToken))
        {
            throw NotFoundException.For("Department", request.DepartmentId, "public identifier");
        }

        if (await _users.GetByPublicIdAsync(managerId.ToString("N"), cancellationToken) is null)
        {
            throw NotFoundException.For("User", managerId, "public identifier");
        }

        string code = (request.Code ?? string.Empty).Trim().ToUpperInvariant();

        if (await _projects.CodeExistsAsync(code, null, cancellationToken))
        {
            throw ConflictException.Duplicate("Project", "code", code);
        }

        ProjectStatus status = EnumValue.Parse<ProjectStatus>(request.Status, "Project status");

        Project project = Project.Create(
            request.Name,
            code,
            request.DepartmentId,
            managerId,
            request.Description,
            status,
            request.StartDateUtc,
            request.TargetEndDateUtc);

        await _projects.AddAsync(project, cancellationToken);
        await _projects.SaveChangesAsync(cancellationToken);

        return ProjectSummary.FromProject(project);
    }
}
