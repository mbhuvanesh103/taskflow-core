using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

namespace EnterpriseTaskManagement.Application.Common.Services;

/// <summary>
/// Central task authorization. Visibility and write ownership are derived from
/// the caller's validated token, never from a request body. Reads that are not
/// allowed return 404 so a caller cannot probe for tasks outside their scope;
/// writes that are not allowed return 403.
/// </summary>
public sealed class TaskAccessService
{
    private readonly ITaskRepository _tasks;
    private readonly IProjectRepository _projects;

    public TaskAccessService(ITaskRepository tasks, IProjectRepository projects)
    {
        _tasks = tasks;
        _projects = projects;
    }

    /// <summary>Loads a task the caller is allowed to read (Admin all, Manager led projects, Employee assigned).</summary>
    public async Task<TaskItem> GetVisibleTaskAsync(
        string publicId,
        CallerContext caller,
        CancellationToken cancellationToken)
    {
        TaskItem task = await GetTaskAsync(publicId, cancellationToken);

        if (caller.IsAdmin)
        {
            return task;
        }

        if (caller.IsManager)
        {
            Project? project = await _projects.GetByPublicIdAsync(task.ProjectId, cancellationToken);

            if (project is null || !project.IsManagedBy(caller.PublicId))
            {
                throw TaskNotFound(publicId);
            }

            return task;
        }

        if (!task.IsAssignedTo(caller.PublicId))
        {
            throw TaskNotFound(publicId);
        }

        return task;
    }

    /// <summary>Loads a task the caller is allowed to modify (Admin all, Manager led projects).</summary>
    public async Task<TaskItem> GetManageableTaskAsync(
        string publicId,
        CallerContext caller,
        CancellationToken cancellationToken)
    {
        TaskItem task = await GetTaskAsync(publicId, cancellationToken);
        Project? project = await _projects.GetByPublicIdAsync(task.ProjectId, cancellationToken);

        if (project is null)
        {
            throw TaskNotFound(publicId);
        }

        if (!caller.IsAdmin && (!caller.IsManager || !project.IsManagedBy(caller.PublicId)))
        {
            throw new ForbiddenAccessException(
                "A manager may only change tasks in projects they lead.");
        }

        return task;
    }

    /// <summary>Loads a project the caller may add tasks to (Admin all, Manager led projects).</summary>
    public async Task<Project> GetManageableProjectAsync(
        Guid projectPublicId,
        CallerContext caller,
        CancellationToken cancellationToken)
    {
        Project? project = await _projects.GetByPublicIdAsync(projectPublicId, cancellationToken);

        if (project is null)
        {
            throw NotFoundException.For("Project", projectPublicId, "public identifier");
        }

        if (!caller.IsAdmin && (!caller.IsManager || !project.IsManagedBy(caller.PublicId)))
        {
            throw new ForbiddenAccessException(
                "A manager may only add tasks to projects they lead.");
        }

        return project;
    }

    private async Task<TaskItem> GetTaskAsync(string publicId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(publicId, out Guid parsed) || parsed == Guid.Empty)
        {
            throw TaskNotFound(publicId);
        }

        TaskItem? task = await _tasks.GetByPublicIdAsync(parsed, cancellationToken);

        if (task is null)
        {
            throw TaskNotFound(publicId);
        }

        return task;
    }

    private static NotFoundException TaskNotFound(string publicId) =>
        NotFoundException.For("Task", publicId, "public identifier");
}
