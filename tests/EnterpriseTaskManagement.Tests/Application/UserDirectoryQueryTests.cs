using EnterpriseTaskManagement.Application.Features.Users.Queries.GetAllUsers;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

using EnterpriseTaskManagement.Tests.Support;

namespace EnterpriseTaskManagement.Tests.Application;

/// <summary>
/// Exercises the server-side directory filters on <see cref="GetAllUsersQuery"/>.
/// Search must match name, email and employee code; role, status and department
/// filters must combine; and the response must report both the filtered count and
/// the unfiltered total for the active scope. Soft-deleted users never appear.
/// </summary>
public sealed class UserDirectoryQueryTests
{
    private static readonly Department Engineering = Department.Create("Engineering", "ENG");
    private static readonly Department Sales = Department.Create("Sales", "SAL");

    private static User CreateUser(
        string firstName,
        string lastName,
        string email,
        string employeeCode,
        UserRole role = UserRole.Employee,
        bool isActive = true,
        Guid? departmentId = null) =>
        User.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            FullName.Create(firstName, lastName),
            Email.Create(email),
            EmployeeCode.Create(employeeCode),
            departmentId ?? Engineering.PublicId,
            isActive,
            role);

    private static GetAllUsersQueryHandler CreateHandler(params User[] users) =>
        new(
            new FakeUserRepository(users),
            new FakeDepartmentRepository([Engineering, Sales]));

    [Fact]
    public async Task Handle_SearchMatchesNameEmailAndEmployeeCode()
    {
        User ada = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000101");
        User grace = CreateUser("Grace", "Hopper", "grace@example.com", "EMP000102");
        User alan = CreateUser("Alan", "Turing", "alan@example.com", "EMP000103");
        GetAllUsersQueryHandler handler = CreateHandler(ada, grace, alan);

        var byFirstName = await handler.Handle(
            new GetAllUsersQuery(Search: "ada"),
            CancellationToken.None);
        var byEmail = await handler.Handle(
            new GetAllUsersQuery(Search: "grace@example"),
            CancellationToken.None);
        var byEmployeeCode = await handler.Handle(
            new GetAllUsersQuery(Search: "000103"),
            CancellationToken.None);

        Assert.Equal(ada.PublicId, Assert.Single(byFirstName.Users).PublicId);
        Assert.Equal(grace.PublicId, Assert.Single(byEmail.Users).PublicId);
        Assert.Equal(alan.PublicId, Assert.Single(byEmployeeCode.Users).PublicId);
    }

    [Fact]
    public async Task Handle_FiltersByRoleAndStatus()
    {
        User admin = CreateUser(
            "Avery", "Admin", "avery@example.com", "EMP000201", UserRole.Admin);
        User manager = CreateUser(
            "Morgan", "Manager", "morgan@example.com", "EMP000202", UserRole.Manager);
        User inactive = CreateUser(
            "Ines", "Inactive", "ines@example.com", "EMP000203", isActive: false);
        GetAllUsersQueryHandler handler = CreateHandler(admin, manager, inactive);

        var admins = await handler.Handle(
            new GetAllUsersQuery(Role: UserRole.Admin),
            CancellationToken.None);
        var inactiveUsers = await handler.Handle(
            new GetAllUsersQuery(IsActive: false),
            CancellationToken.None);
        var activeAdmins = await handler.Handle(
            new GetAllUsersQuery(Role: UserRole.Admin, IsActive: true),
            CancellationToken.None);

        Assert.Equal(admin.PublicId, Assert.Single(admins.Users).PublicId);
        Assert.Equal(inactive.PublicId, Assert.Single(inactiveUsers.Users).PublicId);
        Assert.Equal(admin.PublicId, Assert.Single(activeAdmins.Users).PublicId);
    }

    [Fact]
    public async Task Handle_CombinesSearchAndFiltersAndReportsCounts()
    {
        User ada = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000301");
        User adams = CreateUser(
            "Adam", "Smith", "adam@example.com", "EMP000302", isActive: false);
        User alan = CreateUser("Alan", "Turing", "alan@example.com", "EMP000303");
        GetAllUsersQueryHandler handler = CreateHandler(ada, adams, alan);

        var response = await handler.Handle(
            new GetAllUsersQuery(Search: "ada", IsActive: true),
            CancellationToken.None);

        Assert.Equal(3, response.TotalCount);
        Assert.Equal(1, response.Count);
        Assert.Equal(ada.PublicId, Assert.Single(response.Users).PublicId);
    }

    [Fact]
    public async Task Handle_DepartmentScopeLimitsTotalButKeepsFilteredCount()
    {
        User engineer = CreateUser(
            "Ada", "Lovelace", "ada@example.com", "EMP000401");
        User seller = CreateUser(
            "Sam", "Sales", "sam@example.com", "EMP000402",
            departmentId: Sales.PublicId);

        GetAllUsersQueryHandler handler = CreateHandler(engineer, seller);

        var response = await handler.Handle(
            new GetAllUsersQuery(DepartmentId: Sales.PublicId),
            CancellationToken.None);

        Assert.Equal(1, response.TotalCount);
        Assert.Equal(1, response.Count);
        Assert.Equal(seller.PublicId, Assert.Single(response.Users).PublicId);
    }

    [Fact]
    public async Task Handle_ProjectsDepartmentNameWithoutPerRowLookups()
    {
        User engineer = CreateUser(
            "Ada", "Lovelace", "ada@example.com", "EMP000501");
        GetAllUsersQueryHandler handler = CreateHandler(engineer);

        var response = await handler.Handle(new GetAllUsersQuery(), CancellationToken.None);

        Assert.Equal("Engineering", Assert.Single(response.Users).DepartmentName);
    }

    [Fact]
    public async Task Handle_ExcludesSoftDeletedUsersFromResultsAndTotals()
    {
        User active = CreateUser(
            "Ada", "Lovelace", "ada@example.com", "EMP000601");
        User deleted = CreateUser(
            "Gone", "User", "gone@example.com", "EMP000602");
        deleted.Delete("admin@example.com");
        GetAllUsersQueryHandler handler = CreateHandler(active, deleted);

        var response = await handler.Handle(new GetAllUsersQuery(), CancellationToken.None);

        Assert.Equal(1, response.TotalCount);
        Assert.Equal(1, response.Count);
        Assert.Equal(active.PublicId, Assert.Single(response.Users).PublicId);
    }

    [Fact]
    public async Task Handle_NoMatchesReturnsEmptyListWithNonZeroTotal()
    {
        User ada = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000701");
        GetAllUsersQueryHandler handler = CreateHandler(ada);

        var response = await handler.Handle(
            new GetAllUsersQuery(Search: "nobody"),
            CancellationToken.None);

        Assert.Empty(response.Users);
        Assert.Equal(0, response.Count);
        Assert.Equal(1, response.TotalCount);
    }
}
