using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        await _context.Users.AddAsync(user, cancellationToken);
    }

    public async Task<List<User>> GetAllAsync(
        Guid? departmentId,
        CancellationToken cancellationToken)
    {
        IQueryable<User> query = _context.Users.AsNoTracking();
        if (departmentId is { } value && value != Guid.Empty)
        {
            query = query.Where(user => user.DepartmentId == value);
        }

        return await query
            .OrderBy(user => user.Name.FirstName)
            .ThenBy(user => user.Name.LastName)
            .ToListAsync(cancellationToken);
    }

    public Task<List<User>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken) =>
        _context.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .OrderBy(user => user.PublicId)
            .ToListAsync(cancellationToken);

    public async Task<List<User>> SearchAsync(
        Guid? departmentId,
        string? search,
        UserRole? role,
        bool? isActive,
        CancellationToken cancellationToken)
    {
        IQueryable<User> query = ApplyDirectoryFilters(
            _context.Users.AsNoTracking(),
            departmentId,
            search,
            role,
            isActive);

        return await query
            .OrderBy(user => user.Name.FirstName)
            .ThenBy(user => user.Name.LastName)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(Guid? departmentId, CancellationToken cancellationToken)
    {
        IQueryable<User> query = _context.Users.AsNoTracking();

        if (departmentId is { } value && value != Guid.Empty)
        {
            query = query.Where(user => user.DepartmentId == value);
        }

        return query.CountAsync(cancellationToken);
    }

    public Task<int> CountActiveByDepartmentAsync(
        Guid departmentPublicId,
        CancellationToken cancellationToken) =>
        _context.Users
            .AsNoTracking()
            .CountAsync(user =>
                !user.IsDeleted
                && user.IsActive
                && user.DepartmentId == departmentPublicId, cancellationToken);

    public async Task<User?> GetByPublicIdAsync(
        string publicId,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(publicId, out Guid parsed))
        {
            return null;
        }

        return await _context.Users
            .FirstOrDefaultAsync(user => user.PublicId == parsed, cancellationToken);
    }

    public async Task<User?> GetByPublicIdIncludingDeletedAsync(
        string publicId,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(publicId, out Guid parsed))
        {
            return null;
        }

        return await _context.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(user => user.PublicId == parsed, cancellationToken);
    }

    public async Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken)
    {
        // UPDLOCK + HOLDLOCK makes this a locking read: inside the surrounding
        // serializable transaction, a second delete/deactivate request blocks
        // here until the first commits and then observes the reduced count. This
        // is what prevents two callers removing the last active administrator
        // simultaneously.
        const string sql =
            "SELECT COUNT(*) AS [Value] FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) " +
            "WHERE [IsDeleted] = 0 AND [IsActive] = 1 AND [Role] = 'Admin'";

        return await _context.Database
            .SqlQueryRaw<int>(sql)
            .SingleAsync(cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(
        Email email,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);

        string value = email.Value;

        return await _context.Users
            .FirstOrDefaultAsync(user => user.Email.Value == value, cancellationToken);
    }

    public async Task<bool> EmailExistsAsync(
        string email,
        Guid? excludingUserPublicId,
        CancellationToken cancellationToken)
    {
        string value = email.Trim().ToLowerInvariant();

        return await _context.Users.AnyAsync(
            user => user.Email.Value == value
                && (excludingUserPublicId == null || user.PublicId != excludingUserPublicId),
            cancellationToken);
    }

    public async Task<bool> EmployeeCodeExistsAsync(
        string employeeCode,
        Guid? excludingUserPublicId,
        CancellationToken cancellationToken)
    {
        string value = employeeCode.Trim().ToUpperInvariant();

        return await _context.Users.AnyAsync(
            user => user.EmployeeCode.Value == value
                && (excludingUserPublicId == null || user.PublicId != excludingUserPublicId),
            cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<User> ApplyDirectoryFilters(
        IQueryable<User> query,
        Guid? departmentId,
        string? search,
        UserRole? role,
        bool? isActive)
    {
        if (departmentId is { } value && value != Guid.Empty)
        {
            query = query.Where(user => user.DepartmentId == value);
        }

        if (role is { } requiredRole)
        {
            query = query.Where(user => user.Role == requiredRole);
        }

        if (isActive is { } requiredStatus)
        {
            query = query.Where(user => user.IsActive == requiredStatus);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            // Lower-case both sides so the match does not depend on the database
            // collation. Email is stored normalized, employee codes are upper-case.
            string term = search.Trim().ToLowerInvariant();

            query = query.Where(user =>
                user.Name.FirstName.ToLower().Contains(term)
                || user.Name.LastName.ToLower().Contains(term)
                || (user.Name.FirstName + " " + user.Name.LastName).ToLower().Contains(term)
                || user.Email.Value.ToLower().Contains(term)
                || user.EmployeeCode.Value.ToLower().Contains(term));
        }

        return query;
    }
}
