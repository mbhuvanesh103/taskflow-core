using EnterpriseTaskManagement.Domain.Entities.Projects;

namespace EnterpriseTaskManagement.Application.Interfaces.Persistence;

/// <summary>
/// Persistence contract for the Project aggregate. The Application layer only
/// knows public ids; internal bigint identities never cross the API.
/// </summary>
public interface IProjectRepository
{
    Task AddAsync(Project project, CancellationToken cancellationToken);

    Task<List<Project>> GetAllAsync(
        Guid? departmentId,
        Guid? managerId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Lists every project row including soft-deleted ones. Read-only; used by
    /// the audit activity feed so removals appear in history.
    /// </summary>
    Task<List<Project>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken);

    Task<Project?> GetByPublicIdAsync(Guid publicId, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid publicId, CancellationToken cancellationToken);

    Task<bool> CodeExistsAsync(
        string code,
        Guid? excludingProjectPublicId,
        CancellationToken cancellationToken);

    /// <summary>Public ids of the non-deleted projects led by the given manager.</summary>
    Task<List<Guid>> GetManagedProjectIdsAsync(
        Guid managerPublicId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Counts non-deleted projects in the department scope. Used by the
    /// department detail view and by safe-deletion checks.
    /// </summary>
    Task<int> CountByDepartmentAsync(
        Guid departmentPublicId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Directory search used by <c>GET /api/Projects</c>. <paramref name="search"/>
    /// matches name, code or description; <paramref name="status"/>, department and
    /// manager narrow further. Only non-deleted projects are returned.
    /// </summary>
    Task<List<Project>> SearchAsync(
        string? search,
        ProjectStatus? status,
        Guid? departmentId,
        Guid? managerId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Counts non-deleted projects before the directory filters are applied, so
    /// the UI can show an accurate "filtered of total" figure.
    /// </summary>
    Task<int> CountAsync(CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
