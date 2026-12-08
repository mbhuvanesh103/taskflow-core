using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Tasks.Queries.GetAllTasks;

public sealed class GetAllTasksQueryHandler
    : IRequestHandler<GetAllTasksQuery, GetAllTasksResponse>
{
    private readonly ITaskRepository _tasks;
    private readonly IProjectRepository _projects;

    public GetAllTasksQueryHandler(ITaskRepository tasks, IProjectRepository projects)
    {
        _tasks = tasks;
        _projects = projects;
    }

    public async Task<GetAllTasksResponse> Handle(
        GetAllTasksQuery request,
        CancellationToken cancellationToken)
    {
        CallerContext caller = request.Caller;
        TaskScope scope = await TaskScope.ResolveAsync(caller, _projects, cancellationToken);

        // A Manager may not ask for a project they do not lead, and an Employee
        // may not ask for somebody else's assignments. These are explicit
        // filters from the client, so reject them instead of silently widening.
        if (request.ProjectId is { } projectId
            && projectId != Guid.Empty
            && !scope.AllowsProject(projectId))
        {
            throw new ForbiddenAccessException(
                "A manager may only view tasks in projects they lead.");
        }

        if (caller.IsEmployee
            && request.AssignedUserId is { } assignee
            && assignee != Guid.Empty
            && assignee != caller.PublicId)
        {
            throw new ForbiddenAccessException("You may only view tasks assigned to you.");
        }

        List<TaskSummary> summaries = (await _tasks.SearchAsync(
                request.Search,
                request.Status,
                request.Priority,
                request.ProjectId,
                request.AssignedUserId,
                scope.AllowedProjectIds,
                scope.RequiredAssigneeId,
                cancellationToken))
            .Select(TaskSummary.FromTask)
            .ToList();

        int totalCount = await _tasks.CountAsync(cancellationToken);

        return new GetAllTasksResponse(summaries, summaries.Count, totalCount);
    }
}
