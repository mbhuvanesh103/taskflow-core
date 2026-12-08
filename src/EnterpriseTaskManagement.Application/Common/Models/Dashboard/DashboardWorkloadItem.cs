namespace EnterpriseTaskManagement.Application.Common.Models.Dashboard;

/// <summary>
/// Per-assignee workload inside the caller's task scope. Available to Admins
/// and Managers only: an Employee only sees their own assignments, so a
/// distribution across colleagues would leak work they may not read.
/// </summary>
/// <param name="UserPublicId">Stable public id of the assignee.</param>
/// <param name="UserName">Display name of the assignee, or a safe fallback.</param>
/// <param name="ActiveTasks">Assigned tasks whose status is not <c>Completed</c>.</param>
/// <param name="OverdueTasks">Active assigned tasks with a due date before the current UTC instant.</param>
/// <param name="CompletedTasks">Assigned tasks whose status is <c>Completed</c>.</param>
public sealed record DashboardWorkloadItem(
    Guid UserPublicId,
    string UserName,
    int ActiveTasks,
    int OverdueTasks,
    int CompletedTasks);
