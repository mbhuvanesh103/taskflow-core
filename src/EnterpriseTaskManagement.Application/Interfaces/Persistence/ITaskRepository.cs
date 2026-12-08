using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

namespace EnterpriseTaskManagement.Application.Interfaces.Persistence;

/// <summary>
/// Persistence contract for the task aggregate. Every visibility filter is
/// applied by the caller (the API derives it from the token) and enforced again
/// by the database query, never by the client.
/// </summary>
public interface ITaskRepository
{
    Task AddAsync(TaskItem task, CancellationToken cancellationToken);

    /// <summary>
    /// Lists non-deleted tasks. <paramref name="allowedProjectIds"/> restricts
    /// the result to those projects (used for Managers); <paramref name="requiredAssigneeId"/>
    /// restricts it to tasks assigned to that user (used for Employees).
    /// </summary>
    Task<List<TaskItem>> GetAllAsync(
        Guid? projectId,
        Guid? assignedUserId,
        IReadOnlyCollection<Guid>? allowedProjectIds,
        Guid? requiredAssigneeId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Lists every task row including soft-deleted ones. Read-only; used by the
    /// audit activity feed so removals appear in history.
    /// </summary>
    Task<List<TaskItem>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken);

    Task<TaskItem?> GetByPublicIdAsync(Guid publicId, CancellationToken cancellationToken);

    /// <summary>
    /// Directory search used by <c>GET /api/Tasks</c>. The scope arguments are
    /// the caller's <see cref="Common.Security.TaskScope"/> resolution and are
    /// always applied ahead of the user-supplied filters, so a caller can never
    /// widen their own visibility. <paramref name="search"/> matches title or
    /// description; status and priority narrow further. Only non-deleted tasks
    /// are returned.
    /// </summary>
    Task<List<TaskItem>> SearchAsync(
        string? search,
        TaskItemStatus? status,
        TaskPriority? priority,
        Guid? projectId,
        Guid? assignedUserId,
        IReadOnlyCollection<Guid>? allowedProjectIds,
        Guid? requiredAssigneeId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Counts non-deleted tasks before the scope and directory filters are
    /// applied, so the UI can show an accurate "filtered of total" figure.
    /// </summary>
    Task<int> CountAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Open tasks of the scope whose due date is in the past — the deadline
    /// condition for derived notifications. Scope arguments follow the same
    /// rules as <see cref="GetAllAsync"/>.
    /// </summary>
    Task<List<TaskItem>> GetOverdueTasksAsync(
        IReadOnlyCollection<Guid>? allowedProjectIds,
        Guid? requiredAssigneeId,
        DateTimeOffset currentTimeUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// Open tasks of the scope whose due date falls inside the window between
    /// <paramref name="fromUtc"/> (inclusive) and
    /// <paramref name="horizonUtc"/> (inclusive) — the "due soon" conditions
    /// for derived notifications. The two queries are separate so each can
    /// filter server-side; callers never combine them into one oversized set.
    /// </summary>
    Task<List<TaskItem>> GetDueSoonTasksAsync(
        IReadOnlyCollection<Guid>? allowedProjectIds,
        Guid? requiredAssigneeId,
        DateTimeOffset fromUtc,
        DateTimeOffset horizonUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// Counts non-deleted tasks that belong to a project. Used by the safe
    /// project-deletion check.
    /// </summary>
    Task<int> CountByProjectAsync(
        Guid projectPublicId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Aggregates the task figures for one project — total, completed, pending
    /// (not yet completed) and overdue (past the due date and not completed) —
    /// plus the number of distinct assignees. Real task data only; nothing is
    /// invented. Computed in a single grouped query.
    /// </summary>
    Task<ProjectTaskCounts> GetProjectTaskCountsAsync(
        Guid projectPublicId,
        DateTimeOffset currentTimeUtc,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
