namespace EnterpriseTaskManagement.Application.Common.Models.Dashboard;

/// <summary>
/// Task-side dashboard read model. Every number counts only tasks that are not
/// soft-deleted and that fall inside the caller's server-derived scope.
/// </summary>
/// <param name="Total">Tasks in scope.</param>
/// <param name="Completed">Tasks whose status is <c>Completed</c>.</param>
/// <param name="Pending">Tasks whose status is not <c>Completed</c> (open work).</param>
/// <param name="Overdue">
/// Tasks with a due date strictly before the current UTC instant whose status is
/// not <c>Completed</c>.
/// </param>
/// <param name="DueToday">
/// Tasks whose due date falls inside the current UTC calendar day
/// (<c>[today 00:00Z, tomorrow 00:00Z)</c>) and whose status is not <c>Completed</c>.
/// </param>
/// <param name="Unassigned">Tasks in scope with no assignee.</param>
/// <param name="ByStatus">Counts per <c>TaskItemStatus</c> name.</param>
/// <param name="ByPriority">Counts per <c>TaskPriority</c> name.</param>
/// <param name="RecentlyCreated">
/// Up to five tasks in scope, newest creation first. Empty when persistence has
/// not stamped a creation instant for any task.
/// </param>
/// <param name="RecentlyCompleted">
/// Up to five completed tasks in scope, most recently completed first.
/// </param>
/// <param name="OverdueTasks">
/// Up to five open tasks in scope with the earliest due dates.
/// </param>
/// <param name="Workload">
/// Per-assignee distribution for Admins and Managers. <c>null</c> for an
/// Employee, who may only read their own assignments.
/// </param>
public sealed record DashboardTaskMetrics(
    int Total,
    int Completed,
    int Pending,
    int Overdue,
    int DueToday,
    int Unassigned,
    IReadOnlyList<DashboardCount> ByStatus,
    IReadOnlyList<DashboardCount> ByPriority,
    IReadOnlyList<DashboardTaskActivity> RecentlyCreated,
    IReadOnlyList<DashboardTaskActivity> RecentlyCompleted,
    IReadOnlyList<DashboardTaskActivity> OverdueTasks,
    IReadOnlyList<DashboardWorkloadItem>? Workload);
