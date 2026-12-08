using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Users;

namespace EnterpriseTaskManagement.Application.Common.Security;

/// <summary>
/// Task visibility filter derived from the caller's role:
/// Admin sees everything, a Manager sees tasks in projects they lead, and an
/// Employee sees only tasks assigned to themselves.
/// </summary>
public sealed record TaskScope(
    IReadOnlyCollection<Guid>? AllowedProjectIds,
    Guid? RequiredAssigneeId)
{
    public static async Task<TaskScope> ResolveAsync(
        CallerContext caller,
        IProjectRepository projects,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(caller);
        ArgumentNullException.ThrowIfNull(projects);

        return caller.Role switch
        {
            UserRole.Admin => new TaskScope(null, null),
            UserRole.Manager => new TaskScope(
                await projects.GetManagedProjectIdsAsync(caller.PublicId, cancellationToken),
                null),
            _ => new TaskScope(null, caller.PublicId),
        };
    }

    /// <summary>True when the task belongs to the projects this scope may read.</summary>
    public bool AllowsProject(Guid projectId) =>
        AllowedProjectIds is null || AllowedProjectIds.Contains(projectId);

    /// <summary>True when a task assigned to the supplied user is visible.</summary>
    public bool AllowsAssignee(Guid? assignedUserId) =>
        RequiredAssigneeId is null || (assignedUserId is { } assignee && assignee == RequiredAssigneeId);
}
