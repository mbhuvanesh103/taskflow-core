using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Projects;

using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Persistence.Repositories;

public sealed class ProjectRepository : IProjectRepository
{
    private readonly ApplicationDbContext _context;

    public ProjectRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Project project, CancellationToken cancellationToken)
    {
        await _context.Projects.AddAsync(project, cancellationToken);
    }

    public async Task<List<Project>> GetAllAsync(
        Guid? departmentId,
        Guid? managerId,
        CancellationToken cancellationToken)
    {
        IQueryable<Project> query = _context.Projects.AsNoTracking();

        if (departmentId is { } department && department != Guid.Empty)
        {
            query = query.Where(project => project.DepartmentId == department);
        }

        if (managerId is { } manager && manager != Guid.Empty)
        {
            query = query.Where(project => project.ManagerId == manager);
        }

        return await query
            .OrderBy(project => project.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<List<Project>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken) =>
        _context.Projects
            .AsNoTracking()
            .IgnoreQueryFilters()
            .OrderBy(project => project.PublicId)
            .ToListAsync(cancellationToken);

    public async Task<List<Project>> SearchAsync(
        string? search,
        ProjectStatus? status,
        Guid? departmentId,
        Guid? managerId,
        CancellationToken cancellationToken)
    {
        IQueryable<Project> query = ApplyDirectoryFilters(
            _context.Projects.AsNoTracking(),
            search,
            status,
            departmentId,
            managerId);

        return await query
            .OrderBy(project => project.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(CancellationToken cancellationToken) =>
        _context.Projects
            .AsNoTracking()
            .CountAsync(cancellationToken);

    public Task<int> CountByDepartmentAsync(
        Guid departmentPublicId,
        CancellationToken cancellationToken) =>
        _context.Projects
            .AsNoTracking()
            .CountAsync(project =>
                !project.IsDeleted && project.DepartmentId == departmentPublicId,
                cancellationToken);

    public async Task<Project?> GetByPublicIdAsync(
        Guid publicId,
        CancellationToken cancellationToken)
    {
        if (publicId == Guid.Empty)
        {
            return null;
        }

        return await _context.Projects
            .FirstOrDefaultAsync(project => project.PublicId == publicId, cancellationToken);
    }

    public async Task<bool> ExistsAsync(Guid publicId, CancellationToken cancellationToken)
    {
        if (publicId == Guid.Empty)
        {
            return false;
        }

        return await _context.Projects
            .AnyAsync(project => project.PublicId == publicId, cancellationToken);
    }

    public async Task<bool> CodeExistsAsync(
        string code,
        Guid? excludingProjectPublicId,
        CancellationToken cancellationToken)
    {
        string value = code.Trim().ToUpperInvariant();

        return await _context.Projects.AnyAsync(
            project => project.Code == value
                && (excludingProjectPublicId == null || project.PublicId != excludingProjectPublicId),
            cancellationToken);
    }

    public async Task<List<Guid>> GetManagedProjectIdsAsync(
        Guid managerPublicId,
        CancellationToken cancellationToken)
    {
        if (managerPublicId == Guid.Empty)
        {
            return [];
        }

        return await _context.Projects
            .AsNoTracking()
            .Where(project => project.ManagerId == managerPublicId)
            .Select(project => project.PublicId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<Project> ApplyDirectoryFilters(
        IQueryable<Project> query,
        string? search,
        ProjectStatus? status,
        Guid? departmentId,
        Guid? managerId)
    {
        if (status is { } requiredStatus)
        {
            query = query.Where(project => project.Status == requiredStatus);
        }

        if (departmentId is { } department && department != Guid.Empty)
        {
            query = query.Where(project => project.DepartmentId == department);
        }

        if (managerId is { } manager && manager != Guid.Empty)
        {
            query = query.Where(project => project.ManagerId == manager);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            // Lower-cased on both sides so the match does not depend on the
            // database collation.
            string term = search.Trim().ToLowerInvariant();

            query = query.Where(project =>
                project.Name.ToLower().Contains(term)
                || project.Code.ToLower().Contains(term)
                || (project.Description != null && project.Description.ToLower().Contains(term)));
        }

        return query;
    }
}
