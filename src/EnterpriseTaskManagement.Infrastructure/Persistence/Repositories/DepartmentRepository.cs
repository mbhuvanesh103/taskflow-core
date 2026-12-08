using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Departments;

using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Repositories;

public sealed class DepartmentRepository : IDepartmentRepository
{
    private readonly ApplicationDbContext _context;

    public DepartmentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Department department, CancellationToken cancellationToken)
    {
        await _context.Departments.AddAsync(department, cancellationToken);
    }

    public async Task<List<Department>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _context.Departments
            .AsNoTracking()
            .OrderBy(department => department.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<List<Department>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken) =>
        _context.Departments
            .AsNoTracking()
            .IgnoreQueryFilters()
            .OrderBy(department => department.PublicId)
            .ToListAsync(cancellationToken);

    public async Task<List<Department>> SearchAsync(
        string? search,
        bool? isActive,
        CancellationToken cancellationToken)
    {
        IQueryable<Department> query = ApplyDirectoryFilters(
            _context.Departments.AsNoTracking(),
            search,
            isActive);

        return await query
            .OrderBy(department => department.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(CancellationToken cancellationToken) =>
        _context.Departments
            .AsNoTracking()
            .CountAsync(cancellationToken);

    public async Task<Department?> GetByPublicIdAsync(
        Guid publicId,
        CancellationToken cancellationToken)
    {
        if (publicId == Guid.Empty)
        {
            return null;
        }

        return await _context.Departments
            .FirstOrDefaultAsync(department => department.PublicId == publicId, cancellationToken);
    }

    public async Task<bool> ExistsAsync(Guid publicId, CancellationToken cancellationToken)
    {
        if (publicId == Guid.Empty)
        {
            return false;
        }

        return await _context.Departments
            .AnyAsync(department => department.PublicId == publicId, cancellationToken);
    }

    public async Task<bool> CodeExistsAsync(
        string code,
        Guid? excludingDepartmentPublicId,
        CancellationToken cancellationToken)
    {
        string value = code.Trim().ToUpperInvariant();

        return await _context.Departments.AnyAsync(
            department => department.Code == value
                && (excludingDepartmentPublicId == null || department.PublicId != excludingDepartmentPublicId),
            cancellationToken);
    }

    public Task<bool> NameExistsAsync(
        string name,
        Guid? excludingDepartmentPublicId,
        CancellationToken cancellationToken)
    {
        string value = name.Trim().ToLowerInvariant();

        return _context.Departments.AnyAsync(
            department => department.Name.ToLower() == value
                && (excludingDepartmentPublicId == null || department.PublicId != excludingDepartmentPublicId),
            cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<Department> ApplyDirectoryFilters(
        IQueryable<Department> query,
        string? search,
        bool? isActive)
    {
        if (isActive is { } requiredStatus)
        {
            query = query.Where(department => department.IsActive == requiredStatus);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            // Lower-cased on both sides so the match does not depend on the
            // database collation.
            string term = search.Trim().ToLowerInvariant();

            query = query.Where(department =>
                department.Name.ToLower().Contains(term)
                || (department.Description != null && department.Description.ToLower().Contains(term)));
        }

        return query;
    }
}
