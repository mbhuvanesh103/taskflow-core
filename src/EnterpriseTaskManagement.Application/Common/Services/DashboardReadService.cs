using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Models.Dashboard;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Entities.Users;

namespace EnterpriseTaskManagement.Application.Common.Services;

/// <summary>
/// Server-side dashboard aggregation. Every figure is computed from rows the
/// caller is allowed to see; nothing is supplied by the client and no personal
/// data is exposed. Sections the caller is not entitled to stay <c>null</c> in
/// <see cref="DashboardSummary"/> instead of being reported as zero.
/// </summary>
public sealed class DashboardReadService
{
    private const int RecentLimit = 5;
    private const int WorkloadLimit = 8;

    private readonly IProjectRepository _projects;
    private readonly ITaskRepository _tasks;
    private readonly IUserRepository _users;
    private readonly IDepartmentRepository _departments;

    public DashboardReadService(
        IProjectRepository projects,
        ITaskRepository tasks,
        IUserRepository users,
        IDepartmentRepository departments)
    {
        _projects = projects;
        _tasks = tasks;
        _users = users;
        _departments = departments;
    }

    public async Task<DashboardSummary> GetSummaryAsync(
        CallerContext caller,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        TaskScope scope = await TaskScope.ResolveAsync(caller, _projects, cancellationToken);
        List<TaskItem> tasks = await _tasks.GetAllAsync(
            null,
            null,
            scope.AllowedProjectIds,
            scope.RequiredAssigneeId,
            cancellationToken);

        TaskCounts taskCounts = CountTasks(tasks, now);

        List<Project>? projects = caller.IsEmployee
            ? null
            : await ListProjectsInScopeAsync(caller, cancellationToken);

        DashboardUserMetrics? people = caller.IsAdmin
            ? await GetPeopleMetricsAsync(cancellationToken)
            : null;

        return new DashboardSummary(
            people?.TotalUsers,
            people?.ActiveUsers,
            people?.TotalDepartments,
            people?.ActiveDepartments,
            projects?.Count,
            projects?.Count(project => project.Status == ProjectStatus.Active),
            taskCounts.Total,
            taskCounts.Completed,
            taskCounts.Pending,
            taskCounts.Overdue,
            taskCounts.DueToday);
    }

    public async Task<DashboardTaskMetrics> GetTaskMetricsAsync(
        CallerContext caller,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        TaskScope scope = await TaskScope.ResolveAsync(caller, _projects, cancellationToken);
        List<TaskItem> tasks = await _tasks.GetAllAsync(
            null,
            null,
            scope.AllowedProjectIds,
            scope.RequiredAssigneeId,
            cancellationToken);

        // Project names are only used to label insight rows. Every authenticated
        // role may already read the project list, so this adds no new visibility.
        List<Project> projects = await _projects.GetAllAsync(null, null, cancellationToken);

        // A workload distribution across colleagues is only meaningful (and only
        // authorized) for Admins and Managers. An Employee receives null so the
        // UI cannot mistake a hidden section for an empty one.
        List<User>? users = caller.IsEmployee
            ? null
            : await _users.GetAllAsync(null, cancellationToken);

        return BuildTaskMetrics(tasks, projects, users, now);
    }

    public async Task<DashboardProjectMetrics> GetProjectMetricsAsync(
        CallerContext caller,
        CancellationToken cancellationToken)
    {
        if (caller.IsEmployee)
        {
            throw new ForbiddenAccessException(
                "Project counters are available to managers and admins.");
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        List<Project> projects = await ListProjectsInScopeAsync(caller, cancellationToken);

        // Reuse the projects we just loaded to derive the Manager's task scope,
        // so this request stays at a constant number of database queries.
        IReadOnlyCollection<Guid>? allowedProjectIds = caller.IsAdmin
            ? null
            : projects.Select(project => project.PublicId).ToList();

        List<TaskItem> tasks = await _tasks.GetAllAsync(
            null,
            null,
            allowedProjectIds,
            requiredAssigneeId: null,
            cancellationToken);

        Dictionary<Guid, List<TaskItem>> tasksByProject = tasks
            .GroupBy(task => task.ProjectId)
            .ToDictionary(group => group.Key, group => group.ToList());

        List<DashboardProjectInsight> insights = projects
            .Select(project => BuildProjectInsight(project, tasksByProject, now))
            .ToList();

        List<DashboardProjectInsight> recent = insights
            .OrderByDescending(insight => insight.LastActivityAtUtc ?? DateTimeOffset.MinValue)
            .ThenBy(insight => insight.Name, StringComparer.OrdinalIgnoreCase)
            .Take(RecentLimit)
            .ToList();

        return new DashboardProjectMetrics(
            projects.Count,
            projects.Count(project => project.Status == ProjectStatus.Active),
            tasks.Count,
            tasks.Count(task => task.Status == TaskItemStatus.Completed),
            Enum.GetValues<ProjectStatus>()
                .Select(status => new DashboardCount(
                    status.ToString(),
                    projects.Count(project => project.Status == status)))
                .ToList(),
            recent);
    }

    public async Task<DashboardUserMetrics> GetUserMetricsAsync(
        CallerContext caller,
        CancellationToken cancellationToken)
    {
        if (!caller.IsAdmin)
        {
            throw new ForbiddenAccessException(
                "People counters are available to admins only.");
        }

        return await GetPeopleMetricsAsync(cancellationToken);
    }

    private async Task<List<Project>> ListProjectsInScopeAsync(
        CallerContext caller,
        CancellationToken cancellationToken) =>
        caller.IsAdmin
            ? await _projects.GetAllAsync(null, null, cancellationToken)
            : await _projects.GetAllAsync(null, caller.PublicId, cancellationToken);

    private async Task<DashboardUserMetrics> GetPeopleMetricsAsync(CancellationToken cancellationToken)
    {
        List<User> users = await _users.GetAllAsync(null, cancellationToken);
        List<Department> departments = await _departments.GetAllAsync(cancellationToken);

        return new DashboardUserMetrics(
            users.Count,
            users.Count(user => user.IsActive),
            users.Count(user => !user.IsActive),
            Enum.GetValues<UserRole>()
                .Select(role => new DashboardCount(
                    role.ToString(),
                    users.Count(user => user.Role == role)))
                .ToList(),
            departments.Count,
            departments.Count(department => department.IsActive));
    }

    private static DashboardTaskMetrics BuildTaskMetrics(
        IReadOnlyCollection<TaskItem> tasks,
        IReadOnlyCollection<Project> projects,
        IReadOnlyCollection<User>? users,
        DateTimeOffset now)
    {
        TaskCounts counts = CountTasks(tasks, now);

        Dictionary<Guid, string> projectNames = projects
            .ToDictionary(project => project.PublicId, project => project.Name);

        List<DashboardTaskActivity> recentlyCreated = tasks
            .Where(task => task.CreatedAtUtc != default)
            .OrderByDescending(task => task.CreatedAtUtc)
            .ThenBy(task => task.Title, StringComparer.OrdinalIgnoreCase)
            .Take(RecentLimit)
            .Select(task => ToActivity(task, projectNames))
            .ToList();

        List<DashboardTaskActivity> recentlyCompleted = tasks
            .Where(task => task.CompletedAtUtc.HasValue)
            .OrderByDescending(task => task.CompletedAtUtc)
            .ThenBy(task => task.Title, StringComparer.OrdinalIgnoreCase)
            .Take(RecentLimit)
            .Select(task => ToActivity(task, projectNames))
            .ToList();

        List<DashboardTaskActivity> overdue = tasks
            .Where(task =>
                task.Status != TaskItemStatus.Completed
                && task.DueDateUtc is { } due
                && due < now)
            .OrderBy(task => task.DueDateUtc)
            .ThenBy(task => task.Title, StringComparer.OrdinalIgnoreCase)
            .Take(RecentLimit)
            .Select(task => ToActivity(task, projectNames))
            .ToList();

        IReadOnlyList<DashboardWorkloadItem>? workload = users is null
            ? null
            : BuildWorkload(tasks, users, now);

        return new DashboardTaskMetrics(
            counts.Total,
            counts.Completed,
            counts.Pending,
            counts.Overdue,
            counts.DueToday,
            counts.Unassigned,
            Enum.GetValues<TaskItemStatus>()
                .Select(status => new DashboardCount(
                    status.ToString(),
                    tasks.Count(task => task.Status == status)))
                .ToList(),
            Enum.GetValues<TaskPriority>()
                .Select(priority => new DashboardCount(
                    priority.ToString(),
                    tasks.Count(task => task.Priority == priority)))
                .ToList(),
            recentlyCreated,
            recentlyCompleted,
            overdue,
            workload);
    }

    private static DashboardProjectInsight BuildProjectInsight(
        Project project,
        IReadOnlyDictionary<Guid, List<TaskItem>> tasksByProject,
        DateTimeOffset now)
    {
        List<TaskItem> projectTasks = tasksByProject.TryGetValue(project.PublicId, out List<TaskItem>? found)
            ? found
            : [];

        int completed = projectTasks.Count(task => task.Status == TaskItemStatus.Completed);
        int overdue = projectTasks.Count(task =>
            task.Status != TaskItemStatus.Completed
            && task.DueDateUtc is { } due
            && due < now);
        int completionPercent = projectTasks.Count == 0
            ? 0
            : (int)Math.Round(completed * 100d / projectTasks.Count, MidpointRounding.AwayFromZero);

        return new DashboardProjectInsight(
            project.PublicId,
            project.Name,
            project.Code,
            project.Status.ToString(),
            LastActivity(project),
            projectTasks.Count,
            completed,
            overdue,
            completionPercent);
    }

    private static IReadOnlyList<DashboardWorkloadItem> BuildWorkload(
        IReadOnlyCollection<TaskItem> tasks,
        IReadOnlyCollection<User> users,
        DateTimeOffset now)
    {
        Dictionary<Guid, string> names = users
            .ToDictionary(user => user.PublicId, user => user.Name.Full);

        return tasks
            .Where(task => task.AssignedUserId is { } assignee && assignee != Guid.Empty)
            .GroupBy(task => task.AssignedUserId!.Value)
            .Select(group => new DashboardWorkloadItem(
                group.Key,
                names.TryGetValue(group.Key, out string? name) ? name : "Unavailable user",
                group.Count(task => task.Status != TaskItemStatus.Completed),
                group.Count(task =>
                    task.Status != TaskItemStatus.Completed
                    && task.DueDateUtc is { } due
                    && due < now),
                group.Count(task => task.Status == TaskItemStatus.Completed)))
            .Where(item => item.ActiveTasks > 0)
            .OrderByDescending(item => item.ActiveTasks)
            .ThenByDescending(item => item.OverdueTasks)
            .ThenBy(item => item.UserName, StringComparer.OrdinalIgnoreCase)
            .Take(WorkloadLimit)
            .ToList();
    }

    private static DashboardTaskActivity ToActivity(
        TaskItem task,
        IReadOnlyDictionary<Guid, string> projectNames) =>
        new(
            task.PublicId,
            task.Title,
            task.ProjectId,
            projectNames.TryGetValue(task.ProjectId, out string? projectName) ? projectName : null,
            task.Priority.ToString(),
            task.Status.ToString(),
            task.DueDateUtc,
            task.CompletedAtUtc,
            task.CreatedAtUtc == default ? null : task.CreatedAtUtc);

    private static DateTimeOffset? LastActivity(Project project)
    {
        if (project.ModifiedAtUtc is { } modified)
        {
            return modified;
        }

        return project.CreatedAtUtc == default ? null : project.CreatedAtUtc;
    }

    private static TaskCounts CountTasks(
        IReadOnlyCollection<TaskItem> tasks,
        DateTimeOffset now)
    {
        DateTimeOffset today = new(now.UtcDateTime.Date, TimeSpan.Zero);
        DateTimeOffset tomorrow = today.AddDays(1);

        int completed = tasks.Count(task => task.Status == TaskItemStatus.Completed);
        int overdue = tasks.Count(task =>
            task.Status != TaskItemStatus.Completed
            && task.DueDateUtc is { } due
            && due < now);
        int dueToday = tasks.Count(task =>
            task.Status != TaskItemStatus.Completed
            && task.DueDateUtc is { } due
            && due >= today
            && due < tomorrow);

        return new TaskCounts(
            tasks.Count,
            completed,
            tasks.Count - completed,
            overdue,
            dueToday,
            tasks.Count(task => task.AssignedUserId is null));
    }

    private readonly record struct TaskCounts(
        int Total,
        int Completed,
        int Pending,
        int Overdue,
        int DueToday,
        int Unassigned);
}
