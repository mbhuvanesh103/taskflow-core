namespace EnterpriseTaskManagement.Application.Common.Models;

/// <summary>
/// Task figures for one project, always derived from the real
/// <see cref="Domain.Entities.Tasks.TaskItem"/> rows:
/// <list type="bullet">
/// <item><see cref="Total"/> — every non-deleted task of the project.</item>
/// <item><see cref="Completed"/> — tasks in the Completed state.</item>
/// <item><see cref="Pending"/> — tasks that are not completed (Todo, In
/// progress, Review, Blocked).</item>
/// <item><see cref="Overdue"/> — tasks with a due date in the past that are not
/// completed.</item>
/// <item><see cref="AssignedUserCount"/> — distinct users currently carrying at
/// least one task of the project.</item>
/// </list>
/// </summary>
public sealed record ProjectTaskCounts(
    int Total,
    int Completed,
    int Pending,
    int Overdue,
    int AssignedUserCount);
