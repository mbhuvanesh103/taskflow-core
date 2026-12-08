using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Entities.Users;

using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Activity.Queries.GetActivity;

public sealed class GetActivityQueryHandler
    : IRequestHandler<GetActivityQuery, GetActivityResponse>
{
    public const int DefaultLimit = 50;

    private readonly IUserRepository _users;
    private readonly IDepartmentRepository _departments;
    private readonly IProjectRepository _projects;
    private readonly ITaskRepository _tasks;

    public GetActivityQueryHandler(
        IUserRepository users,
        IDepartmentRepository departments,
        IProjectRepository projects,
        ITaskRepository tasks)
    {
        _users = users;
        _departments = departments;
        _projects = projects;
        _tasks = tasks;
    }

    public async Task<GetActivityResponse> Handle(
        GetActivityQuery request,
        CancellationToken cancellationToken)
    {
        var entries = new List<ActivityEntry>();

        // One fixed read per aggregate family (four queries total, never per
        // row), then the audit stamps — written by the unit of work at commit —
        // are unfolded into entries in memory. Deleted rows are included: the
        // whole point of the feed is the removal history of this workspace.
        // The query filter is ignored by the repositories read here.
        List<User> users = await _users.GetAllIncludingDeletedAsync(cancellationToken);
        entries.AddRange(users.SelectMany<User, ActivityEntry>(entity => Derive(
            "user",
            entity.PublicId,
            entity.Name.Full,
            entity.CreatedAtUtc,
            entity.CreatedBy,
            entity.ModifiedAtUtc,
            entity.ModifiedBy,
            entity.DeletedAtUtc,
            entity.DeletedBy,
            entity.IsDeleted,
            completedAtUtc: null)));

        List<Department> departments = await _departments.GetAllIncludingDeletedAsync(cancellationToken);
        entries.AddRange(departments.SelectMany<Department, ActivityEntry>(entity => Derive(
            "department",
            entity.PublicId,
            entity.Name,
            entity.CreatedAtUtc,
            entity.CreatedBy,
            entity.ModifiedAtUtc,
            entity.ModifiedBy,
            entity.DeletedAtUtc,
            entity.DeletedBy,
            entity.IsDeleted,
            completedAtUtc: null)));

        List<Project> projects = await _projects.GetAllIncludingDeletedAsync(cancellationToken);
        entries.AddRange(projects.SelectMany<Project, ActivityEntry>(entity => Derive(
            "project",
            entity.PublicId,
            $"{entity.Name} ({entity.Code})",
            entity.CreatedAtUtc,
            entity.CreatedBy,
            entity.ModifiedAtUtc,
            entity.ModifiedBy,
            entity.DeletedAtUtc,
            entity.DeletedBy,
            entity.IsDeleted,
            completedAtUtc: null)));

        List<TaskItem> tasks = await _tasks.GetAllIncludingDeletedAsync(cancellationToken);
        entries.AddRange(tasks.SelectMany<TaskItem, ActivityEntry>(entity => Derive(
            "task",
            entity.PublicId,
            entity.Title,
            entity.CreatedAtUtc,
            entity.CreatedBy,
            entity.ModifiedAtUtc,
            entity.ModifiedBy,
            entity.DeletedAtUtc,
            entity.DeletedBy,
            entity.IsDeleted,
            entity.CompletedAtUtc)));

        string? entityType = request.EntityType?.Trim().ToLowerInvariant();

        if (!string.IsNullOrEmpty(entityType))
        {
            entries = entries
                .Where(entry => entry.EntityType == entityType)
                .ToList();
        }

        // The total reflects the request's entity filter, before the page
        // limit cut the feed down — so "X of Y" stays accurate while paging.
        int totalCount = entries.Count;

        int limit = request.Limit ?? DefaultLimit;

        IReadOnlyList<ActivityEntry> page = entries
            .OrderByDescending(entry => entry.TimestampUtc)
            .ThenByDescending(entry => entry.EntityPublicId)
            .Take(limit)
            .ToList();

        return new GetActivityResponse(page, page.Count, totalCount);
    }

    /// <summary>
    /// Unfolds one aggregate's audit stamps into the entries they describe:
    /// creation, last modification, completion (tasks) and soft deletion. An
    /// unstamped field produces no entry — nothing is invented.
    /// </summary>
    private static IEnumerable<ActivityEntry> Derive(
        string entityType,
        Guid entityPublicId,
        string entityLabel,
        DateTimeOffset createdAtUtc,
        string? createdBy,
        DateTimeOffset? modifiedAtUtc,
        string? modifiedBy,
        DateTimeOffset? deletedAtUtc,
        string? deletedBy,
        bool isDeleted,
        DateTimeOffset? completedAtUtc)
    {
        if (createdAtUtc != default)
        {
            yield return new ActivityEntry(
                entityType, entityPublicId, entityLabel, "created", createdBy, createdAtUtc);
        }

        if (modifiedAtUtc is { } modifiedAt && modifiedAt != default)
        {
            yield return new ActivityEntry(
                entityType, entityPublicId, entityLabel, "updated", modifiedBy, modifiedAt);
        }

        if (completedAtUtc is { } completedAt)
        {
            yield return new ActivityEntry(
                entityType, entityPublicId, entityLabel, "completed", modifiedBy, completedAt);
        }

        if (isDeleted && deletedAtUtc is { } deletedAt)
        {
            yield return new ActivityEntry(
                entityType, entityPublicId, entityLabel, "deleted", deletedBy, deletedAt);
        }
    }
}
