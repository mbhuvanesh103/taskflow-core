namespace EnterpriseTaskManagement.Application.Common.Models.Dashboard;

/// <summary>
/// One project inside the caller's scope, with completion figures derived from
/// real tasks. Progress is never invented: when a project has no tasks the
/// counts are zero and <paramref name="CompletionPercent"/> is zero, which the
/// UI presents as "No tasks yet" rather than as a misleading 0% complete.
/// </summary>
/// <param name="PublicId">Stable project identifier used for links.</param>
/// <param name="Name">Project display name.</param>
/// <param name="Code">Project code.</param>
/// <param name="Status">Domain project status name.</param>
/// <param name="LastActivityAtUtc">
/// Last modification instant, falling back to the creation instant when the
/// project has not been modified since it was created. Null only for legacy
/// rows that predate audit stamping.
/// </param>
/// <param name="TotalTasks">Tasks in this project that are inside the caller's task scope.</param>
/// <param name="CompletedTasks">Those tasks whose status is <c>Completed</c>.</param>
/// <param name="OverdueTasks">Open tasks with a due date before the current UTC instant.</param>
/// <param name="CompletionPercent">
/// <c>CompletedTasks / TotalTasks</c> rounded to the nearest whole percent, or 0
/// when the project has no tasks.
/// </param>
public sealed record DashboardProjectInsight(
    Guid PublicId,
    string Name,
    string Code,
    string Status,
    DateTimeOffset? LastActivityAtUtc,
    int TotalTasks,
    int CompletedTasks,
    int OverdueTasks,
    int CompletionPercent);
