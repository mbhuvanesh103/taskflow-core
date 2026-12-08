using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

namespace EnterpriseTaskManagement.Application.Interfaces.Persistence;

public interface IUserRepository
{
    Task AddAsync(User user, CancellationToken cancellationToken);

    /// <summary>
    /// Lists non-deleted users. When <paramref name="departmentId"/> is supplied
    /// only members of that department (identified by its public id) are returned.
    /// </summary>
    Task<List<User>> GetAllAsync(Guid? departmentId, CancellationToken cancellationToken);

    /// <summary>
    /// Lists every user row including soft-deleted ones. Read-only; used by the
    /// audit activity feed so deactivations appear in history.
    /// </summary>
    Task<List<User>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Directory search used by <c>GET /api/Users</c>. Filters are applied in the
    /// database: <paramref name="search"/> matches first name, last name, full
    /// name, email or employee code; <paramref name="role"/> and
    /// <paramref name="isActive"/> narrow by role and account status. Only
    /// non-deleted users are returned, and the result is ordered by name.
    /// </summary>
    Task<List<User>> SearchAsync(
        Guid? departmentId,
        string? search,
        UserRole? role,
        bool? isActive,
        CancellationToken cancellationToken);

    /// <summary>
    /// Counts non-deleted users in the department scope before search/role/status
    /// filters are applied. Used for the directory's "filtered of total" figure.
    /// </summary>
    Task<int> CountAsync(Guid? departmentId, CancellationToken cancellationToken);

    /// <summary>
    /// Counts active, non-deleted members of one department. Used by the
    /// department detail view.
    /// </summary>
    Task<int> CountActiveByDepartmentAsync(
        Guid departmentPublicId,
        CancellationToken cancellationToken);

    Task<User?> GetByPublicIdAsync(
        string publicId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Looks up a user even when it has already been soft-deleted. Used to make a
    /// repeated delete request idempotent instead of reporting a misleading 404.
    /// </summary>
    Task<User?> GetByPublicIdIncludingDeletedAsync(
        string publicId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Counts active, non-deleted administrators. Call this inside a unit-of-work
    /// transaction: the implementation takes an update/serializable lock so two
    /// concurrent removals cannot both observe more than one administrator.
    /// </summary>
    Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken);

    Task<User?> GetByEmailAsync(
        Email email,
        CancellationToken cancellationToken);

    Task<bool> EmailExistsAsync(
        string email,
        Guid? excludingUserPublicId,
        CancellationToken cancellationToken);

    Task<bool> EmployeeCodeExistsAsync(
        string employeeCode,
        Guid? excludingUserPublicId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
