using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Projects;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.DeleteProject;

public sealed class DeleteProjectCommandHandler
    : IRequestHandler<DeleteProjectCommand, DeleteProjectResponse>
{
    private readonly IProjectRepository _projects;
    private readonly ITaskRepository _tasks;

    public DeleteProjectCommandHandler(IProjectRepository projects, ITaskRepository tasks)
    {
        _projects = projects;
        _tasks = tasks;
    }

    public async Task<DeleteProjectResponse> Handle(
        DeleteProjectCommand request,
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

        if (!caller.IsAdmin && (!caller.IsManager || !project.IsManagedBy(caller.PublicId)))
        {
            throw new ForbiddenAccessException(
                "A manager may only remove projects they lead.");
        }

        // A project that still carries tasks must never be removed: the tasks
        // would lose their parent (the reference is restrict-by-design) and
        // could not be reached any more. Cleaning the tasks up is an explicit
        // decision, never a silent side effect of deleting the project.
        int taskCount = await _tasks.CountByProjectAsync(publicId, cancellationToken);

        if (taskCount > 0)
        {
            throw new ConflictException(
                $"Project still has {taskCount} task(s). Remove or reassign them before deleting the project.");
        }

        project.Delete(request.DeletedBy);

        await _projects.SaveChangesAsync(cancellationToken);

        return new DeleteProjectResponse(project.PublicId);
    }
}
