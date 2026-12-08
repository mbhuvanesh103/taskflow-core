using EnterpriseTaskManagement.Application.Common.Interfaces;
using EnterpriseTaskManagement.Application.Common.Models;
using EnterpriseTaskManagement.Application.Interfaces.Persistence;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

namespace EnterpriseTaskManagement.Tests.Support;

/// <summary>
/// In-memory implementations of the persistence contracts used by the
/// authorization and dashboard tests. They mirror the EF behaviour that matters
/// here: soft-deleted rows are invisible and the same scope filters are applied.
/// </summary>
internal sealed class FakeProjectRepository : IProjectRepository
{
    private readonly List<Project> _projects;

    public FakeProjectRepository(IEnumerable<Project>? projects = null) =>
        _projects = projects?.ToList() ?? [];

    public Task AddAsync(Project project, CancellationToken cancellationToken)
    {
        _projects.Add(project);
        return Task.CompletedTask;
    }

    public Task<List<Project>> GetAllAsync(
        Guid? departmentId,
        Guid? managerId,
        CancellationToken cancellationToken) =>
        Task.FromResult(
            _projects
                .Where(project => !project.IsDeleted)
                .Where(project => departmentId is null || project.DepartmentId == departmentId)
                .Where(project => managerId is null || project.ManagerId == managerId)
                .OrderBy(project => project.Name)
                .ToList());

    public Task<List<Project>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_projects.OrderBy(project => project.PublicId).ToList());

    public Task<Project?> GetByPublicIdAsync(Guid publicId, CancellationToken cancellationToken) =>
        Task.FromResult(
            _projects.FirstOrDefault(project => !project.IsDeleted && project.PublicId == publicId));

    public Task<bool> ExistsAsync(Guid publicId, CancellationToken cancellationToken) =>
        Task.FromResult(
            _projects.Any(project => !project.IsDeleted && project.PublicId == publicId));

    public Task<bool> CodeExistsAsync(
        string code,
        Guid? excludingProjectPublicId,
        CancellationToken cancellationToken)
    {
        string normalized = code.Trim().ToUpperInvariant();

        return Task.FromResult(
            _projects.Any(project =>
                !project.IsDeleted
                && project.Code == normalized
                && (excludingProjectPublicId is null || project.PublicId != excludingProjectPublicId)));
    }

    public Task<int> CountByDepartmentAsync(
        Guid departmentPublicId,
        CancellationToken cancellationToken) =>
        Task.FromResult(
            _projects.Count(project =>
                !project.IsDeleted && project.DepartmentId == departmentPublicId));

    public Task<List<Project>> SearchAsync(
        string? search,
        ProjectStatus? status,
        Guid? departmentId,
        Guid? managerId,
        CancellationToken cancellationToken)
    {
        IEnumerable<Project> query = _projects
            .Where(project => !project.IsDeleted)
            .Where(project => status is null || project.Status == status)
            .Where(project => departmentId is null || project.DepartmentId == departmentId)
            .Where(project => managerId is null || project.ManagerId == managerId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();

            query = query.Where(project =>
                project.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                || project.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (project.Description is not null
                    && project.Description.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        return Task.FromResult(query.OrderBy(project => project.Name).ToList());
    }

    public Task<int> CountAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_projects.Count(project => !project.IsDeleted));

    /// <summary>Read-only view of the stored projects for assertions.</summary>
    public IReadOnlyList<Project> Snapshot() => _projects;

    public Task<List<Guid>> GetManagedProjectIdsAsync(
        Guid managerPublicId,
        CancellationToken cancellationToken) =>
        Task.FromResult(
            _projects
                .Where(project => !project.IsDeleted && project.ManagerId == managerPublicId)
                .Select(project => project.PublicId)
                .ToList());

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class FakeTaskRepository : ITaskRepository
{
    private readonly List<TaskItem> _tasks;

    public FakeTaskRepository(IEnumerable<TaskItem>? tasks = null) =>
        _tasks = tasks?.ToList() ?? [];

    public Task AddAsync(TaskItem task, CancellationToken cancellationToken)
    {
        _tasks.Add(task);
        return Task.CompletedTask;
    }

    public Task<List<TaskItem>> GetAllAsync(
        Guid? projectId,
        Guid? assignedUserId,
        IReadOnlyCollection<Guid>? allowedProjectIds,
        Guid? requiredAssigneeId,
        CancellationToken cancellationToken)
    {
        IEnumerable<TaskItem> query = _tasks.Where(task => !task.IsDeleted);

        if (allowedProjectIds is not null)
        {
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

        return Task.FromResult(
            query
                .OrderBy(task => task.DueDateUtc)
                .ThenBy(task => task.Title)
                .ToList());
    }

    public Task<TaskItem?> GetByPublicIdAsync(Guid publicId, CancellationToken cancellationToken) =>
        Task.FromResult(
            _tasks.FirstOrDefault(task => !task.IsDeleted && task.PublicId == publicId));

    public Task<List<TaskItem>> SearchAsync(
        string? search,
        TaskItemStatus? status,
        TaskPriority? priority,
        Guid? projectId,
        Guid? assignedUserId,
        IReadOnlyCollection<Guid>? allowedProjectIds,
        Guid? requiredAssigneeId,
        CancellationToken cancellationToken)
    {
        IEnumerable<TaskItem> query = _tasks.Where(task => !task.IsDeleted);

        if (allowedProjectIds is not null)
        {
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

        query = query
            .Where(task => status is null || task.Status == status)
            .Where(task => priority is null || task.Priority == priority);

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();

            query = query.Where(task =>
                task.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (task.Description is not null
                    && task.Description.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        return Task.FromResult(
            query
                .OrderBy(task => task.DueDateUtc)
                .ThenBy(task => task.Title)
                .ToList());
    }

    public Task<int> CountAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_tasks.Count(task => !task.IsDeleted));

    public Task<List<TaskItem>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_tasks.OrderBy(task => task.PublicId).ToList());

    public Task<List<TaskItem>> GetOverdueTasksAsync(
        IReadOnlyCollection<Guid>? allowedProjectIds,
        Guid? requiredAssigneeId,
        DateTimeOffset currentTimeUtc,
        CancellationToken cancellationToken)
    {
        List<TaskItem> overdue = FilterScope(_tasks, allowedProjectIds, requiredAssigneeId)
            .Where(task => task.Status != TaskItemStatus.Completed)
            .Where(task => task.DueDateUtc is { } due && due < currentTimeUtc)
            .OrderBy(task => task.DueDateUtc)
            .ThenBy(task => task.Title)
            .ToList();

        return Task.FromResult(overdue);
    }

    public Task<List<TaskItem>> GetDueSoonTasksAsync(
        IReadOnlyCollection<Guid>? allowedProjectIds,
        Guid? requiredAssigneeId,
        DateTimeOffset fromUtc,
        DateTimeOffset horizonUtc,
        CancellationToken cancellationToken)
    {
        List<TaskItem> dueSoon = FilterScope(_tasks, allowedProjectIds, requiredAssigneeId)
            .Where(task => task.Status != TaskItemStatus.Completed)
            .Where(task =>
                task.DueDateUtc is { } due
                && due >= fromUtc
                && due <= horizonUtc)
            .OrderBy(task => task.DueDateUtc)
            .ThenBy(task => task.Title)
            .ToList();

        return Task.FromResult(dueSoon);
    }

    private static IEnumerable<TaskItem> FilterScope(
        IEnumerable<TaskItem> tasks,
        IReadOnlyCollection<Guid>? allowedProjectIds,
        Guid? requiredAssigneeId)
    {
        IEnumerable<TaskItem> query = tasks.Where(task => !task.IsDeleted);

        if (allowedProjectIds is not null)
        {
            query = query.Where(task => allowedProjectIds.Contains(task.ProjectId));
        }

        if (requiredAssigneeId is { } requiredAssignee && requiredAssignee != Guid.Empty)
        {
            query = query.Where(task => task.AssignedUserId == requiredAssignee);
        }

        return query;
    }

    public Task<int> CountByProjectAsync(
        Guid projectPublicId,
        CancellationToken cancellationToken) =>
        Task.FromResult(
            _tasks.Count(task =>
                !task.IsDeleted && task.ProjectId == projectPublicId));

    public Task<ProjectTaskCounts> GetProjectTaskCountsAsync(
        Guid projectPublicId,
        DateTimeOffset currentTimeUtc,
        CancellationToken cancellationToken)
    {
        List<TaskItem> projectTasks = _tasks
            .Where(task => !task.IsDeleted && task.ProjectId == projectPublicId)
            .ToList();

        int completed = projectTasks.Count(task => task.Status == TaskItemStatus.Completed);
        int overdue = projectTasks.Count(task =>
            task.DueDateUtc is { } due
            && due < currentTimeUtc
            && task.Status != TaskItemStatus.Completed);
        int assignedUsers = projectTasks
            .Select(task => task.AssignedUserId)
            .Where(assignee => assignee is not null)
            .Distinct()
            .Count();

        return Task.FromResult(new ProjectTaskCounts(
            projectTasks.Count,
            completed,
            projectTasks.Count - completed,
            overdue,
            assignedUsers));
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class FakeUserRepository : IUserRepository
{
    private readonly List<User> _users;

    public FakeUserRepository(IEnumerable<User>? users = null) =>
        _users = users?.ToList() ?? [];

    /// <summary>Read-only view of the stored users for assertions.</summary>
    public IReadOnlyList<User> Snapshot() => _users;

    public Task AddAsync(User user, CancellationToken cancellationToken)
    {
        _users.Add(user);
        return Task.CompletedTask;
    }

    public Task<List<User>> GetAllAsync(Guid? departmentId, CancellationToken cancellationToken) =>
        Task.FromResult(
            _users
                .Where(user => !user.IsDeleted)
                .Where(user => departmentId is null || user.DepartmentId == departmentId)
                .ToList());

    public Task<List<User>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_users.OrderBy(user => user.PublicId).ToList());

    public Task<List<User>> SearchAsync(
        Guid? departmentId,
        string? search,
        UserRole? role,
        bool? isActive,
        CancellationToken cancellationToken)
    {
        IEnumerable<User> query = _users
            .Where(user => !user.IsDeleted)
            .Where(user => departmentId is null || user.DepartmentId == departmentId)
            .Where(user => role is null || user.Role == role)
            .Where(user => isActive is null || user.IsActive == isActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();

            query = query.Where(user =>
                user.Name.FirstName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || user.Name.LastName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || user.Name.Full.Contains(term, StringComparison.OrdinalIgnoreCase)
                || user.Email.Value.Contains(term, StringComparison.OrdinalIgnoreCase)
                || user.EmployeeCode.Value.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return Task.FromResult(
            query
                .OrderBy(user => user.Name.FirstName)
                .ThenBy(user => user.Name.LastName)
                .ToList());
    }

    public Task<int> CountAsync(Guid? departmentId, CancellationToken cancellationToken) =>
        Task.FromResult(
            _users.Count(user =>
                !user.IsDeleted
                && (departmentId is null || user.DepartmentId == departmentId)));


    public Task<int> CountActiveByDepartmentAsync(
        Guid departmentPublicId,
        CancellationToken cancellationToken) =>
        Task.FromResult(
            _users.Count(user =>
                !user.IsDeleted
                && user.IsActive
                && user.DepartmentId == departmentPublicId));

    public Task<User?> GetByPublicIdAsync(string publicId, CancellationToken cancellationToken) =>
        Task.FromResult(
            Guid.TryParse(publicId, out Guid parsed)
                ? _users.FirstOrDefault(user => !user.IsDeleted && user.PublicId == parsed)
                : null);

    public Task<User?> GetByPublicIdIncludingDeletedAsync(
        string publicId,
        CancellationToken cancellationToken) =>
        Task.FromResult(
            Guid.TryParse(publicId, out Guid parsed)
                ? _users.FirstOrDefault(user => user.PublicId == parsed)
                : null);

    public Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken) =>
        Task.FromResult(
            _users.Count(user =>
                !user.IsDeleted
                && user.IsActive
                && user.Role == UserRole.Admin));

    public Task<User?> GetByEmailAsync(Email email, CancellationToken cancellationToken) =>
        Task.FromResult(
            _users.FirstOrDefault(user =>
                string.Equals(user.Email.Value, email.Value, StringComparison.OrdinalIgnoreCase)));

    public Task<bool> EmailExistsAsync(
        string email,
        Guid? excludingUserPublicId,
        CancellationToken cancellationToken)
    {
        string normalized = email.Trim().ToLowerInvariant();

        return Task.FromResult(
            _users.Any(user =>
                string.Equals(user.Email.Value, normalized, StringComparison.Ordinal)
                && (excludingUserPublicId is null || user.PublicId != excludingUserPublicId)));
    }

    public Task<bool> EmployeeCodeExistsAsync(
        string employeeCode,
        Guid? excludingUserPublicId,
        CancellationToken cancellationToken)
    {
        string normalized = employeeCode.Trim().ToUpperInvariant();

        return Task.FromResult(
            _users.Any(user =>
                string.Equals(user.EmployeeCode.Value, normalized, StringComparison.Ordinal)
                && (excludingUserPublicId is null || user.PublicId != excludingUserPublicId)));
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>
/// In-memory unit of work. The transaction gate models the database's locking
/// read: only one guarded transaction can run at a time, so concurrent-removal
/// tests observe the same serialization the SQL Server implementation provides.
/// </summary>
internal sealed class FakeUnitOfWork : IUnitOfWork
{
    private readonly SemaphoreSlim _transactionGate = new(1, 1);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        await _transactionGate.WaitAsync(cancellationToken);
        return new FakeUnitOfWorkTransaction(_transactionGate);
    }

    private sealed class FakeUnitOfWorkTransaction : IUnitOfWorkTransaction
    {
        private readonly SemaphoreSlim _gate;

        public FakeUnitOfWorkTransaction(SemaphoreSlim gate) => _gate = gate;

        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public ValueTask DisposeAsync()
        {
            _gate.Release();
            return ValueTask.CompletedTask;
        }
    }
}

internal sealed class FakeDepartmentRepository : IDepartmentRepository
{
    private readonly List<Department> _departments;

    public FakeDepartmentRepository(IEnumerable<Department>? departments = null) =>
        _departments = departments?.ToList() ?? [];

    /// <summary>Read-only view of the stored departments for assertions.</summary>
    public IReadOnlyList<Department> Snapshot() => _departments;

    public Task AddAsync(Department department, CancellationToken cancellationToken)
    {
        _departments.Add(department);
        return Task.CompletedTask;
    }

    public Task<List<Department>> GetAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_departments.Where(department => !department.IsDeleted).ToList());

    public Task<List<Department>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_departments.OrderBy(department => department.PublicId).ToList());

    public Task<List<Department>> SearchAsync(
        string? search,
        bool? isActive,
        CancellationToken cancellationToken)
    {
        IEnumerable<Department> query = _departments
            .Where(department => !department.IsDeleted)
            .Where(department => isActive is null || department.IsActive == isActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();

            query = query.Where(department =>
                department.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (department.Description is not null
                    && department.Description.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        return Task.FromResult(query.OrderBy(department => department.Name).ToList());
    }

    public Task<int> CountAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_departments.Count(department => !department.IsDeleted));

    public Task<Department?> GetByPublicIdAsync(Guid publicId, CancellationToken cancellationToken) =>
        Task.FromResult(
            _departments.FirstOrDefault(department =>
                !department.IsDeleted && department.PublicId == publicId));

    public Task<bool> ExistsAsync(Guid publicId, CancellationToken cancellationToken) =>
        Task.FromResult(
            _departments.Any(department => !department.IsDeleted && department.PublicId == publicId));

    public Task<bool> CodeExistsAsync(
        string code,
        Guid? excludingDepartmentPublicId,
        CancellationToken cancellationToken)
    {
        string normalized = code.Trim().ToUpperInvariant();

        return Task.FromResult(
            _departments.Any(department =>
                !department.IsDeleted
                && department.Code == normalized
                && (excludingDepartmentPublicId is null || department.PublicId != excludingDepartmentPublicId)));
    }

    public Task<bool> NameExistsAsync(
        string name,
        Guid? excludingDepartmentPublicId,
        CancellationToken cancellationToken)
    {
        string normalized = name.Trim().ToLowerInvariant();

        return Task.FromResult(
            _departments.Any(department =>
                !department.IsDeleted
                && department.Name.Trim().ToLowerInvariant() == normalized
                && (excludingDepartmentPublicId is null || department.PublicId != excludingDepartmentPublicId)));
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
