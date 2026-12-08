using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Tasks;

using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Repositories;

public sealed class TaskRepository : ITaskRepository
{
    private readonly ApplicationDbContext _context;

    public TaskRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken)
    {
        await _context.Tasks.AddAsync(task, cancellationToken);
    }

    public async Task<List<TaskItem>> GetAllAsync(
        Guid? projectId,
        Guid? assignedUserId,
        IReadOnlyCollection<Guid>? allowedProjectIds,
        Guid? requiredAssigneeId,
        CancellationToken cancellationToken)
    {
        IQueryable<TaskItem> query = _context.Tasks.AsNoTracking();

        if (allowedProjectIds is not null)
        {
            if (allowedProjectIds.Count == 0)
            {
                return [];
            }

            query = query.Where(task => allowedProjectIds.Contains(task.ProjectId));
        }

        if (requiredAssigneeId is { } requiredAssignee && requiredAssignee != Guid.Empty)
        {
            query = query.Where(task => task.AssignedUserId == requiredAssignee);
        }

        if (projectId is { } project && project != Guid.Empty)
        {
            query = query.Where(task => task.ProjectId == project);
        }

        if (assignedUserId is { } assignee && assignee != Guid.Empty)
        {
            query = query.Where(task => task.AssignedUserId == assignee);
        }

        return await query
            .OrderBy(task => task.DueDateUtc)
            .ThenBy(task => task.Title)
            .ToListAsync(cancellationToken);
    }

    public async Task<TaskItem?> GetByPublicIdAsync(
        Guid publicId,
        CancellationToken cancellationToken)
    {
        if (publicId == Guid.Empty)
        {
            return null;
        }

        return await _context.Tasks
            .FirstOrDefaultAsync(task => task.PublicId == publicId, cancellationToken);
    }

    public Task<int> CountByProjectAsync(
        Guid projectPublicId,
        CancellationToken cancellationToken) =>
        _context.Tasks
            .AsNoTracking()
            .CountAsync(task =>
                !task.IsDeleted && task.ProjectId == projectPublicId,
                cancellationToken);

    public async Task<List<TaskItem>> SearchAsync(
        string? search,
        TaskItemStatus? status,
        TaskPriority? priority,
        Guid? projectId,
        Guid? assignedUserId,
        IReadOnlyCollection<Guid>? allowedProjectIds,
        Guid? requiredAssigneeId,
        CancellationToken cancellationToken)
    {
        IQueryable<TaskItem> query = _context.Tasks.AsNoTracking();

        if (allowedProjectIds is not null)
        {
            if (allowedProjectIds.Count == 0)
            {
                return [];
            }

            query = query.Where(task => allowedProjectIds.Contains(task.ProjectId));
        }

        if (requiredAssigneeId is { } requiredAssignee && requiredAssignee != Guid.Empty)
        {
            query = query.Where(task => task.AssignedUserId == requiredAssignee);
        }

        if (projectId is { } project && project != Guid.Empty)
        {
            query = query.Where(task => task.ProjectId == project);
        }

        if (assignedUserId is { } assignee && assignee != Guid.Empty)
        {
            query = query.Where(task => task.AssignedUserId == assignee);
        }

        if (status is { } requiredStatus)
        {
            query = query.Where(task => task.Status == requiredStatus);
        }

        if (priority is { } requiredPriority)
        {
            query = query.Where(task => task.Priority == requiredPriority);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            // Lower-cased on both sides so the match does not depend on the
            // database collation.
            string term = search.Trim().ToLowerInvariant();

            query = query.Where(task =>
                task.Title.ToLower().Contains(term)
                || (task.Description != null && task.Description.ToLower().Contains(term)));
        }

        return await query
            .OrderBy(task => task.DueDateUtc)
            .ThenBy(task => task.Title)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(CancellationToken cancellationToken) =>
        _context.Tasks
            .AsNoTracking()
            .CountAsync(cancellationToken);

    public Task<List<TaskItem>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken) =>
        _context.Tasks
            .AsNoTracking()
            .IgnoreQueryFilters()
            .OrderBy(task => task.PublicId)
            .ToListAsync(cancellationToken);

    public Task<List<TaskItem>> GetOverdueTasksAsync(
        IReadOnlyCollection<Guid>? allowedProjectIds,
        Guid? requiredAssigneeId,
        DateTimeOffset currentTimeUtc,
        CancellationToken cancellationToken)
    {
        IQueryable<TaskItem> query = ApplyScopeFilters(_context.Tasks.AsNoTracking(), allowedProjectIds);

        if (requiredAssigneeId is { } requiredAssignee && requiredAssignee != Guid.Empty)
        {
            query = query.Where(task => task.AssignedUserId == requiredAssignee);
        }

        return query
            .Where(task =>
                task.DueDateUtc != null
                && task.DueDateUtc < currentTimeUtc
                && task.Status != TaskItemStatus.Completed)
            .OrderBy(task => task.DueDateUtc)
            .ThenBy(task => task.Title)
            .ToListAsync(cancellationToken);
    }

    public Task<List<TaskItem>> GetDueSoonTasksAsync(
        IReadOnlyCollection<Guid>? allowedProjectIds,
        Guid? requiredAssigneeId,
        DateTimeOffset fromUtc,
        DateTimeOffset horizonUtc,
        CancellationToken cancellationToken)
    {
        IQueryable<TaskItem> query = ApplyScopeFilters(_context.Tasks.AsNoTracking(), allowedProjectIds);

        if (requiredAssigneeId is { } requiredAssignee && requiredAssignee != Guid.Empty)
        {
            query = query.Where(task => task.AssignedUserId == requiredAssignee);
        }

        return query
            .Where(task =>
                task.DueDateUtc != null
                && task.DueDateUtc >= fromUtc
                && task.DueDateUtc <= horizonUtc
                && task.Status != TaskItemStatus.Completed)
            .OrderBy(task => task.DueDateUtc)
            .ThenBy(task => task.Title)
            .ToListAsync(cancellationToken);
    }

    private IQueryable<TaskItem> ApplyScopeFilters(
        IQueryable<TaskItem> query,
        IReadOnlyCollection<Guid>? allowedProjectIds)
    {
        if (allowedProjectIds is not null)
        {
            if (allowedProjectIds.Count == 0)
            {
                // An empty scope reads nothing — keep the query constant cheap.
                query = query.Where(task => false);
            }
            else
            {
                query = query.Where(task => allowedProjectIds.Contains(task.ProjectId));
            }
        }

        return query;
    }

    public async Task<ProjectTaskCounts> GetProjectTaskCountsAsync(
        Guid projectPublicId,
        DateTimeOffset currentTimeUtc,
        CancellationToken cancellationToken)
    {
        if (projectPublicId == Guid.Empty)
        {
            return new ProjectTaskCounts(0, 0, 0, 0, 0);
        }

        // A single grouped query produces every figure: four conditional counts
        // and one distinct-assignee count over the same set of non-deleted
        // project tasks. The global query filter already excludes deleted rows;
        // the explicit check keeps the intent visible.
        var aggregate = await _context.Tasks
            .AsNoTracking()
            .Where(task => !task.IsDeleted && task.ProjectId == projectPublicId)
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Total = group.Count(),
                Completed = group.Count(task => task.Status == TaskItemStatus.Completed),
                Overdue = group.Count(task =>
                    task.DueDateUtc != null
                    && task.DueDateUtc < currentTimeUtc
                    && task.Status != TaskItemStatus.Completed),
                AssignedUsers = group
                    .Where(task => task.AssignedUserId != null)
                    .Select(task => task.AssignedUserId!.Value)
                    .Distinct()
                    .Count(),
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (aggregate is null)
        {
            return new ProjectTaskCounts(0, 0, 0, 0, 0);
        }

        return new ProjectTaskCounts(
            aggregate.Total,
            aggregate.Completed,
            aggregate.Total - aggregate.Completed,
            aggregate.Overdue,
            aggregate.AssignedUsers);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
