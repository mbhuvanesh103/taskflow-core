namespace EnterpriseTaskManagement.Application.Common.Models.Dashboard;

/// <summary>
/// A compact task entry for the dashboard's insight lists. It exposes only the
/// fields needed to identify the task and explain why it appears (created,
/// completed or overdue) — never personal data beyond the assignee grouping
/// that <see cref="DashboardWorkloadItem"/> already summarises.
/// </summary>
/// <param name="PublicId">Stable task identifier used for links.</param>
/// <param name="Title">Task title.</param>
/// <param name="ProjectId">Public id of the owning project.</param>
/// <param name="ProjectName">Display name of the owning project, when resolvable.</param>
/// <param name="Priority">Domain priority name.</param>
/// <param name="Status">Domain workflow status name.</param>
/// <param name="DueDateUtc">Due date, when one is set.</param>
/// <param name="CompletedAtUtc">Completion instant, when the task is completed.</param>
/// <param name="CreatedAtUtc">Creation instant stamped by persistence, when available.</param>
public sealed record DashboardTaskActivity(
    Guid PublicId,
    string Title,
    Guid ProjectId,
    string? ProjectName,
    string Priority,
    string Status,
    DateTimeOffset? DueDateUtc,
    DateTimeOffset? CompletedAtUtc,
    DateTimeOffset? CreatedAtUtc);
