using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Features.Departments.Queries.GetAllDepartments;
using EnterpriseTaskManagement.Application.Features.Departments.Queries.GetDepartmentByPublicId;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

using EnterpriseTaskManagement.Tests.Support;

namespace EnterpriseTaskManagement.Tests.Application;

/// <summary>
/// Exercises the server-side directory filters on <see cref="GetAllDepartmentsQuery"/>
/// and the detail query <see cref="GetDepartmentByPublicIdQuery"/>. Search must
/// match name and description, the status filter must combine with it, and the
/// response must report both the filtered count and the unfiltered total.
/// Soft-deleted departments never appear. The detail view reports aggregate
/// member and project counts without loading rows.
/// </summary>
public sealed class DepartmentDirectoryQueryTests
{
    private static User CreateUser(
        string email,
        string employeeCode,
        Guid departmentId,
        bool isActive = true) =>
        User.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            FullName.Create("Test", "User"),
            Email.Create(email),
            EmployeeCode.Create(employeeCode),
            departmentId,
            isActive,
            UserRole.Employee);

    private static int _projectCounter;

    private static Project CreateProject(Guid departmentId) =>
        Project.Create(
            "Apollo",
            $"APL-{++_projectCounter:D4}",
            departmentId,
            Guid.NewGuid());

    private static GetAllDepartmentsQueryHandler CreateListHandler(
        params Department[] departments) =>
        new(new FakeDepartmentRepository(departments));

    private static GetDepartmentByPublicIdQueryHandler CreateDetailHandler(
        Department department,
        User[]? users = null,
        Project[]? projects = null) =>
        new(
            new FakeDepartmentRepository([department]),
            new FakeUserRepository(users ?? []),
            new FakeProjectRepository(projects ?? []));

    [Fact]
    public async Task Handle_SearchMatchesNameAndDescription()
    {
        var engineering = Department.Create("Engineering", "ENG", "Builds the platform");
        var sales = Department.Create("Sales", "SAL");
        var hr = Department.Create("People Operations", "HR-OPS");
        GetAllDepartmentsQueryHandler handler = CreateListHandler(engineering, sales, hr);

        var byName = await handler.Handle(
            new GetAllDepartmentsQuery(Search: "sales"),
            CancellationToken.None);
        var byDescription = await handler.Handle(
            new GetAllDepartmentsQuery(Search: "platform"),
            CancellationToken.None);

        Assert.Equal(sales.PublicId, Assert.Single(byName.Departments).PublicId);
        Assert.Equal(engineering.PublicId, Assert.Single(byDescription.Departments).PublicId);
    }

    [Fact]
    public async Task Handle_FiltersByActiveStatusAndCombinesWithSearch()
    {
        var active = Department.Create("Engineering", "ENG");
        var inactive = Department.Create("Legacy Support", "LEG", null, isActive: false);
        GetAllDepartmentsQueryHandler handler = CreateListHandler(active, inactive);

        var activeOnly = await handler.Handle(
            new GetAllDepartmentsQuery(IsActive: true),
            CancellationToken.None);
        var inactiveOnly = await handler.Handle(
            new GetAllDepartmentsQuery(IsActive: false),
            CancellationToken.None);
        var combined = await handler.Handle(
            new GetAllDepartmentsQuery(Search: "support", IsActive: false),
            CancellationToken.None);
        var conflicting = await handler.Handle(
            new GetAllDepartmentsQuery(Search: "support", IsActive: true),
            CancellationToken.None);

        Assert.Equal(active.PublicId, Assert.Single(activeOnly.Departments).PublicId);
        Assert.Equal(inactive.PublicId, Assert.Single(inactiveOnly.Departments).PublicId);
        Assert.Equal(inactive.PublicId, Assert.Single(combined.Departments).PublicId);
        Assert.Empty(conflicting.Departments);
    }

    [Fact]
    public async Task Handle_ReportsFilteredCountAndUnfilteredTotal()
    {
        var engineering = Department.Create("Engineering", "ENG");
        var sales = Department.Create("Sales", "SAL");
        var finance = Department.Create("Finance", "FIN");
        GetAllDepartmentsQueryHandler handler = CreateListHandler(engineering, sales, finance);

        var response = await handler.Handle(
            new GetAllDepartmentsQuery(Search: "sal"),
            CancellationToken.None);

        Assert.Equal(3, response.TotalCount);
        Assert.Equal(1, response.Count);
        Assert.Equal(sales.PublicId, Assert.Single(response.Departments).PublicId);
    }

    [Fact]
    public async Task Handle_ExcludesSoftDeletedDepartmentsFromResultsAndTotals()
    {
        var active = Department.Create("Engineering", "ENG");
        var deleted = Department.Create("Legacy Support", "LEG");
        deleted.Delete("admin@example.com");
        GetAllDepartmentsQueryHandler handler = CreateListHandler(active, deleted);

        var response = await handler.Handle(new GetAllDepartmentsQuery(), CancellationToken.None);

        Assert.Equal(1, response.TotalCount);
        Assert.Equal(1, response.Count);
        Assert.Equal(active.PublicId, Assert.Single(response.Departments).PublicId);
    }

    [Fact]
    public async Task Handle_NoMatchesReturnsEmptyListWithNonZeroTotal()
    {
        var engineering = Department.Create("Engineering", "ENG");
        GetAllDepartmentsQueryHandler handler = CreateListHandler(engineering);

        var response = await handler.Handle(
            new GetAllDepartmentsQuery(Search: "nobody"),
            CancellationToken.None);

        Assert.Empty(response.Departments);
        Assert.Equal(0, response.Count);
        Assert.Equal(1, response.TotalCount);
    }

    [Fact]
    public async Task Handle_DetailReturnsDepartmentWithCounts()
    {
        var engineering = Department.Create("Engineering", "ENG", "Builds things");
        User member = CreateUser("ada@example.com", "EMP000101", engineering.PublicId);
        User inactiveMember = CreateUser(
            "offline@example.com", "EMP000102", engineering.PublicId, isActive: false);
        User elsewhere = CreateUser("other@example.com", "EMP000103", Guid.NewGuid());
        Project apollo = CreateProject(engineering.PublicId);
        Project apolloToo = CreateProject(engineering.PublicId);

        GetDepartmentByPublicIdQueryHandler handler = CreateDetailHandler(
            engineering,
            [member, inactiveMember, elsewhere],
            [apollo, apolloToo]);

        var detail = await handler.Handle(
            new GetDepartmentByPublicIdQuery(engineering.PublicId.ToString()),
            CancellationToken.None);

        Assert.Equal(engineering.PublicId, detail.PublicId);
        Assert.Equal("Engineering", detail.Name);
        Assert.Equal("Builds things", detail.Description);
        Assert.True(detail.IsActive);
        // Only active members are counted; inactive and other-department users
        // are excluded, and deleted projects do not inflate the figure.
        Assert.Equal(1, detail.ActiveEmployeeCount);
        Assert.Equal(2, detail.ProjectCount);
    }

    [Fact]
    public async Task Handle_DetailCountsIgnoreDeletedUsersAndProjects()
    {
        var engineering = Department.Create("Engineering", "ENG");
        User member = CreateUser("ada@example.com", "EMP000201", engineering.PublicId);
        User deleted = CreateUser("gone@example.com", "EMP000202", engineering.PublicId);
        deleted.Delete("admin@example.com");
        Project apollo = CreateProject(engineering.PublicId);
        apollo.Delete("admin@example.com");

        GetDepartmentByPublicIdQueryHandler handler = CreateDetailHandler(
            engineering,
            [member, deleted],
            [apollo]);

        var detail = await handler.Handle(
            new GetDepartmentByPublicIdQuery(engineering.PublicId.ToString()),
            CancellationToken.None);

        Assert.Equal(1, detail.ActiveEmployeeCount);
        Assert.Equal(0, detail.ProjectCount);
    }

    [Fact]
    public async Task Handle_DetailRejectsUnknownPublicId()
    {
        GetDepartmentByPublicIdQueryHandler handler = CreateDetailHandler(
            Department.Create("Engineering", "ENG"));

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new GetDepartmentByPublicIdQuery(Guid.NewGuid().ToString()),
            CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new GetDepartmentByPublicIdQuery("not-a-guid"),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_DetailRejectsSoftDeletedDepartment()
    {
        var deleted = Department.Create("Legacy Support", "LEG");
        deleted.Delete("admin@example.com");
        GetDepartmentByPublicIdQueryHandler handler = CreateDetailHandler(deleted);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new GetDepartmentByPublicIdQuery(deleted.PublicId.ToString()),
            CancellationToken.None));
    }
}
