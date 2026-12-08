namespace EnterpriseTaskManagement.Application.Common.Models.Dashboard;

/// <summary>
/// Project-side dashboard read model. Counts exclude soft-deleted projects and
/// respect the caller's server-derived scope (a Manager only sees the projects
/// they lead). Completion figures are derived from the tasks the caller may
/// already read in those projects.
/// </summary>
/// <param name="Total">Projects in scope.</param>
/// <param name="Active">Projects whose status is <c>Active</c>.</param>
/// <param name="TaskTotal">Tasks in scope across these projects.</param>
/// <param name="TaskCompleted">Those tasks whose status is <c>Completed</c>.</param>
/// <param name="ByStatus">
/// Counts per <c>ProjectStatus</c> name — Planned / Active / OnHold / Completed /
/// Cancelled, exactly as the Domain defines them.
/// </param>
/// <param name="Recent">
/// Up to five projects in scope, most recently modified (or created) first.
/// </param>
public sealed record DashboardProjectMetrics(
    int Total,
    int Active,
    int TaskTotal,
    int TaskCompleted,
    IReadOnlyList<DashboardCount> ByStatus,
    IReadOnlyList<DashboardProjectInsight> Recent);
