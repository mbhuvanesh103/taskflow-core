using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Notifications.Queries.GetNotifications;

public sealed class GetNotificationsQueryHandler
    : IRequestHandler<GetNotificationsQuery, GetNotificationsResponse>
{
    /// <summary>
    /// How far ahead a due date still counts as "due soon". Overdue and due-soon
    /// windows are disjoint (the past vs the next 24 hours), so a task can never
    /// produce both notifications.
    /// </summary>
    private static readonly TimeSpan DueSoonWindow = TimeSpan.FromHours(24);

    private readonly ITaskRepository _tasks;
    private readonly IProjectRepository _projects;

    public GetNotificationsQueryHandler(ITaskRepository tasks, IProjectRepository projects)
    {
        _tasks = tasks;
        _projects = projects;
    }

    public async Task<GetNotificationsResponse> Handle(
        GetNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        CallerContext caller = request.Caller;

        TaskScope scope = await TaskScope.ResolveAsync(caller, _projects, cancellationToken);
        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;

        List<TaskItem> overdueTasks = await _tasks.GetOverdueTasksAsync(
            scope.AllowedProjectIds,
            scope.RequiredAssigneeId,
            nowUtc,
            cancellationToken);

        List<TaskItem> dueSoonTasks = await _tasks.GetDueSoonTasksAsync(
            scope.AllowedProjectIds,
            scope.RequiredAssigneeId,
            nowUtc,
            nowUtc + DueSoonWindow,
            cancellationToken);

        List<Project> lateProjects = await GetPastTargetEndProjectsAsync(
            caller,
            nowUtc,
            cancellationToken);

        var notifications = new List<NotificationItem>(overdueTasks.Count + dueSoonTasks.Count + lateProjects.Count);

        notifications.AddRange(overdueTasks.Select(task => new NotificationItem(
            "overdue-task",
            "high",
            $"“{task.Title}” is overdue",
            "task",
            task.PublicId,
            task.Title,
            task.DueDateUtc!.Value)));

        notifications.AddRange(dueSoonTasks.Select(task => new NotificationItem(
            "due-soon-task",
            "medium",
            $"“{task.Title}” is due within 24 hours",
            "task",
            task.PublicId,
            task.Title,
            task.DueDateUtc!.Value)));

        notifications.AddRange(lateProjects.Select(project => new NotificationItem(
            "project-past-target-end",
            "low",
            $"Project “{project.Name} ({project.Code})” is past its target end date",
            "project",
            project.PublicId,
            $"{project.Name} ({project.Code})",
            project.TargetEndDateUtc!.Value)));

        var ordered = notifications
            .OrderBy(item => item.Type switch
            {
                "overdue-task" => 0,
                "due-soon-task" => 1,
                _ => 2,
            })
            .ThenBy(item => item.TimestampUtc)
            .ToList();

        return new GetNotificationsResponse(ordered, ordered.Count);
    }

    /// <summary>
    /// Projects still open whose target end date passed. Visible only to roles
    /// that can see the project at all: an Admin sees all, a Manager their own,
    /// an Employee none. Mixed in-memory filtering over an already-scoped set —
    /// no per-row follow-up queries.
    /// </summary>
    private async Task<List<Project>> GetPastTargetEndProjectsAsync(
        CallerContext caller,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        if (caller.IsEmployee)
        {
            return [];
        }

        List<Project> candidates = caller.IsAdmin
            ? await _projects.GetAllAsync(null, null, cancellationToken)
            : await _projects.SearchAsync(null, null, null, caller.PublicId, cancellationToken);

        return candidates
            .Where(project => !project.IsDeleted)
            .Where(project => project.IsOpen && project.TargetEndDateUtc is { } end && end < nowUtc)
            .OrderBy(project => project.TargetEndDateUtc)
            .ThenBy(project => project.Name)
            .ToList();
    }
}
