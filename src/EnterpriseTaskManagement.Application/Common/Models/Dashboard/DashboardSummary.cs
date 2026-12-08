namespace EnterpriseTaskManagement.Application.Common.Models.Dashboard;

/// <summary>
/// Headline counters for the landing dashboard. Sections the caller is not
/// entitled to are <c>null</c> rather than zero, so a scoped caller can never
/// mistake "hidden" for "none": an Employee receives task figures only, a Manager
/// receives project and task figures for the projects they lead, and only an
/// Admin receives the organization-wide people figures.
/// </summary>
/// <param name="TotalUsers">Non-deleted users. Admin only.</param>
/// <param name="ActiveUsers">Non-deleted users whose <c>IsActive</c> is true. Admin only.</param>
/// <param name="TotalDepartments">Non-deleted departments. Admin only.</param>
/// <param name="ActiveDepartments">Non-deleted departments whose <c>IsActive</c> is true. Admin only.</param>
/// <param name="TotalProjects">Projects in the caller's scope. Admin/Manager only.</param>
/// <param name="ActiveProjects">Projects whose status is <c>Active</c>. Admin/Manager only.</param>
/// <param name="TotalTasks">Tasks in the caller's scope.</param>
/// <param name="CompletedTasks">Tasks whose status is <c>Completed</c>.</param>
/// <param name="PendingTasks">Tasks whose status is not <c>Completed</c> (open work).</param>
/// <param name="OverdueTasks">Open tasks with a due date before the current UTC instant.</param>
/// <param name="DueTodayTasks">Open tasks due inside the current UTC calendar day.</param>
public sealed record DashboardSummary(
    int? TotalUsers,
    int? ActiveUsers,
    int? TotalDepartments,
    int? ActiveDepartments,
    int? TotalProjects,
    int? ActiveProjects,
    int TotalTasks,
    int CompletedTasks,
    int PendingTasks,
    int OverdueTasks,
    int DueTodayTasks);
