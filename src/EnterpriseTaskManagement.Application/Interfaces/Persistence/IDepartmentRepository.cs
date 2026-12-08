using EnterpriseTaskManagement.Domain.Entities.Departments;

namespace EnterpriseTaskManagement.Application.Interfaces.Persistence;

/// <summary>
/// Persistence contract for the Department aggregate. The Application layer
/// only knows PublicId — internal database identities never cross the API.
/// </summary>
public interface IDepartmentRepository
{
    Task AddAsync(Department department, CancellationToken cancellationToken);

    /// <summary>
    /// All non-deleted departments, ordered by name. Used where the complete list
    /// is required (pickers, dashboards); the directory uses <see cref="SearchAsync"/>.
    /// </summary>
    Task<List<Department>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Lists every department row including soft-deleted ones. Read-only; used
    /// by the audit activity feed so removals appear in history.
    /// </summary>
    Task<List<Department>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Directory search used by <c>GET /api/Departments</c>. <paramref name="search"/>
    /// matches name or description and <paramref name="isActive"/> narrows by status.
    /// Only non-deleted departments are returned, ordered by name.
    /// </summary>
    Task<List<Department>> SearchAsync(
        string? search,
        bool? isActive,
        CancellationToken cancellationToken);

    /// <summary>
    /// Counts non-deleted departments before any filter is applied, so the
    /// directory can show an accurate "filtered of total" figure.
    /// </summary>
    Task<int> CountAsync(CancellationToken cancellationToken);

    Task<Department?> GetByPublicIdAsync(Guid publicId, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(Guid publicId, CancellationToken cancellationToken);

    Task<bool> CodeExistsAsync(
        string code,
        Guid? excludingDepartmentPublicId,
        CancellationToken cancellationToken);

    /// <summary>
    /// True when another non-deleted department already uses the given display
    /// name (case-insensitive). Used to prevent duplicate department names.
    /// </summary>
    Task<bool> NameExistsAsync(
        string name,
        Guid? excludingDepartmentPublicId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
