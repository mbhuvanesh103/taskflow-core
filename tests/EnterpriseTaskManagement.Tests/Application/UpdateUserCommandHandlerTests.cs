using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Features.Users.Commands.UpdateUser;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

using EnterpriseTaskManagement.Tests.Support;

namespace EnterpriseTaskManagement.Tests.Application;

/// <summary>
/// Covers profile, role, department, employee-code and status changes through
/// <see cref="UpdateUserCommandHandler"/>. The handler is the last line of defence
/// for privileged changes, so the admin check and the active-administrator
/// invariant are exercised here independently of the controller policy.
/// </summary>
public sealed class UpdateUserCommandHandlerTests
{
    private static readonly CallerContext AdminCaller =
        new(Guid.NewGuid(), UserRole.Admin);

    private static readonly CallerContext ManagerCaller =
        new(Guid.NewGuid(), UserRole.Manager);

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

    private static UpdateUserCommandHandler CreateHandler(
        FakeUserRepository users,
        params Department[] departments) =>
        new(users, new FakeDepartmentRepository(departments), new FakeUnitOfWork());

    private static UpdateUserCommand CommandFor(
        User user,
        string firstName = "Updated",
        string lastName = "Name",
        string? email = null,
        Guid? departmentId = null,
        bool? isActive = null,
        UserRole? role = null,
        string? employeeCode = null,
        CallerContext? caller = null) =>
        new(
            user.PublicId.ToString("N"),
            firstName,
            lastName,
            email ?? user.Email.Value,
            departmentId ?? user.DepartmentId,
            isActive,
            role,
            employeeCode,
            caller ?? AdminCaller);

    [Fact]
    public async Task Handle_UpdatesProfileDepartmentAndEmployeeCode()
    {
        User user = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000801");
        var users = new FakeUserRepository([user]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering, Sales);

        var summary = await handler.Handle(
            CommandFor(
                user,
                "Ada",
                "Byron",
                email: "ada.byron@example.com",
                departmentId: Sales.PublicId,
                employeeCode: "EMP000802"),
            CancellationToken.None);

        Assert.Equal("Ada Byron", summary.FullName);
        Assert.Equal("ada.byron@example.com", summary.Email);
        Assert.Equal("EMP000802", summary.EmployeeCode);
        Assert.Equal(Sales.PublicId, summary.DepartmentId);
        Assert.Equal("Sales", summary.DepartmentName);

        Assert.Equal("Ada", user.Name.FirstName);
        Assert.Equal("Byron", user.Name.LastName);
        Assert.Equal("ada.byron@example.com", user.Email.Value);
        Assert.Equal("EMP000802", user.EmployeeCode.Value);
        Assert.Equal(Sales.PublicId, user.DepartmentId);
    }

    [Fact]
    public async Task Handle_PromotesEmployeeToAdmin()
    {
        User user = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000811");
        var users = new FakeUserRepository([user]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        var summary = await handler.Handle(
            CommandFor(user, role: UserRole.Admin),
            CancellationToken.None);

        Assert.Equal("Admin", summary.Role);
        Assert.Equal(UserRole.Admin, user.Role);
        Assert.True(user.IsActive);
    }

    [Fact]
    public async Task Handle_DeactivatesAndReactivatesUser()
    {
        User user = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000821");
        User otherAdmin = CreateUser(
            "Other", "Admin", "other.admin@example.com", "EMP000822", UserRole.Admin);
        var users = new FakeUserRepository([user, otherAdmin]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        var deactivated = await handler.Handle(
            CommandFor(user, isActive: false),
            CancellationToken.None);

        Assert.False(deactivated.IsActive);
        Assert.False(user.IsActive);

        var reactivated = await handler.Handle(
            CommandFor(user, isActive: true),
            CancellationToken.None);

        Assert.True(reactivated.IsActive);
        Assert.True(user.IsActive);
    }

    [Fact]
    public async Task Handle_ChangesUserRoleToManager()
    {
        User user = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000831");
        var users = new FakeUserRepository([user]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        var summary = await handler.Handle(
            CommandFor(user, role: UserRole.Manager),
            CancellationToken.None);

        Assert.Equal("Manager", summary.Role);
        Assert.Equal(UserRole.Manager, user.Role);
    }

    [Fact]
    public async Task Handle_RejectsNonAdminCaller()
    {
        User user = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000841");
        var users = new FakeUserRepository([user]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            CommandFor(user, role: UserRole.Admin, caller: ManagerCaller),
            CancellationToken.None));

        Assert.Equal(UserRole.Employee, user.Role);
        Assert.Equal("Ada", user.Name.FirstName);
    }

    [Fact]
    public async Task Handle_RejectsMissingCaller()
    {
        User user = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000851");
        var users = new FakeUserRepository([user]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            new UpdateUserCommand(
                user.PublicId.ToString("N"),
                "Ada",
                "Lovelace",
                "ada@example.com",
                Engineering.PublicId,
                Role: UserRole.Admin),
            CancellationToken.None));

        Assert.Equal(UserRole.Employee, user.Role);
    }

    [Fact]
    public async Task Handle_AllowsSavingUnchangedEmailAndEmployeeCode()
    {
        User user = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000865");
        var users = new FakeUserRepository([user]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        var summary = await handler.Handle(
            CommandFor(user, firstName: "Ada", lastName: "Lovelace"),
            CancellationToken.None);

        Assert.Equal("ada@example.com", summary.Email);
        Assert.Equal("EMP000865", summary.EmployeeCode);
    }

    [Fact]
    public async Task Handle_RejectsDuplicateEmail()
    {
        User first = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000861");
        User second = CreateUser("Grace", "Hopper", "grace@example.com", "EMP000862");
        var users = new FakeUserRepository([first, second]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            CommandFor(second, email: "ada@example.com"),
            CancellationToken.None));

        Assert.Equal("grace@example.com", second.Email.Value);
    }

    [Fact]
    public async Task Handle_RejectsDuplicateEmployeeCode()
    {
        User first = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000871");
        User second = CreateUser("Grace", "Hopper", "grace@example.com", "EMP000872");
        var users = new FakeUserRepository([first, second]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            CommandFor(second, employeeCode: "EMP000871"),
            CancellationToken.None));

        Assert.Equal("EMP000872", second.EmployeeCode.Value);
    }

    [Fact]
    public async Task Handle_RejectsUnknownDepartment()
    {
        User user = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000881");
        var users = new FakeUserRepository([user]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            CommandFor(user, departmentId: Guid.NewGuid()),
            CancellationToken.None));

        Assert.Equal(Engineering.PublicId, user.DepartmentId);
    }

    [Fact]
    public async Task Handle_RejectsTransferIntoInactiveDepartment()
    {
        // Moving an employee into a department that is being phased out would
        // silently grow it; only the person's own department may be inactive.
        User user = CreateUser("Ada", "Lovelace", "ada@example.com", "EMP000891");
        Department legacy = Department.Create("Legacy Support", "LEG", null, isActive: false);
        var users = new FakeUserRepository([user]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering, legacy);

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            CommandFor(user, departmentId: legacy.PublicId),
            CancellationToken.None));

        Assert.Contains("Inactive departments", error.Message, StringComparison.Ordinal);
        Assert.Equal(Engineering.PublicId, user.DepartmentId);
        Assert.Equal("Ada", user.Name.FirstName);
    }

    [Fact]
    public async Task Handle_AllowsProfileEditInsideSameInactiveDepartment()
    {
        // An employee inside an inactive department must still be editable
        // (name, role, status): staying in the same department is not a
        // transfer and never inflates the phase-out candidate.
        Department legacy = Department.Create("Legacy Support", "LEG", null, isActive: false);
        User user = User.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            FullName.Create("Ada", "Lovelace"),
            Email.Create("ada@example.com"),
            EmployeeCode.Create("EMP000901"),
            legacy.PublicId,
            true,
            UserRole.Employee);
        var users = new FakeUserRepository([user]);
        UpdateUserCommandHandler handler = CreateHandler(users, legacy);

        var summary = await handler.Handle(
            CommandFor(user, departmentId: legacy.PublicId),
            CancellationToken.None);

        Assert.Equal("Legacy Support", summary.DepartmentName);
        Assert.Equal(legacy.PublicId, user.DepartmentId);
        Assert.Equal("Updated", user.Name.FirstName);
    }

    [Fact]
    public async Task Handle_RejectsUnknownUser()
    {
        var users = new FakeUserRepository();
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new UpdateUserCommand(
                Guid.NewGuid().ToString("N"),
                "Ada",
                "Lovelace",
                "ada@example.com",
                Engineering.PublicId,
                Caller: AdminCaller),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_LastActiveAdminCannotBeDemoted()
    {
        User admin = CreateUser(
            "Avery", "Admin", "avery@example.com", "EMP000891", UserRole.Admin);
        var users = new FakeUserRepository([admin]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            CommandFor(admin, role: UserRole.Employee),
            CancellationToken.None));

        Assert.Equal(UserRole.Admin, admin.Role);
        Assert.True(admin.IsActive);
    }

    [Fact]
    public async Task Handle_LastActiveAdminCannotBeDeactivated()
    {
        User admin = CreateUser(
            "Avery", "Admin", "avery@example.com", "EMP000901", UserRole.Admin);
        var users = new FakeUserRepository([admin]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            CommandFor(admin, isActive: false),
            CancellationToken.None));

        Assert.Equal(UserRole.Admin, admin.Role);
        Assert.True(admin.IsActive);
    }

    [Fact]
    public async Task Handle_AllowsDemotingOneOfTwoActiveAdmins()
    {
        User first = CreateUser(
            "Avery", "Admin", "avery@example.com", "EMP000911", UserRole.Admin);
        User second = CreateUser(
            "Blake", "Admin", "blake@example.com", "EMP000912", UserRole.Admin);
        var users = new FakeUserRepository([first, second]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        var summary = await handler.Handle(
            CommandFor(second, role: UserRole.Manager),
            CancellationToken.None);

        Assert.Equal("Manager", summary.Role);
        Assert.Equal(UserRole.Admin, first.Role);
        Assert.Equal(UserRole.Manager, second.Role);
    }

    [Fact]
    public async Task Handle_AllowsDemotingAnInactiveAdmin()
    {
        User inactiveAdmin = CreateUser(
            "Ines", "Admin", "ines@example.com", "EMP000921",
            UserRole.Admin,
            isActive: false);
        User activeAdmin = CreateUser(
            "Avery", "Admin", "avery.admin@example.com", "EMP000922", UserRole.Admin);
        var users = new FakeUserRepository([inactiveAdmin, activeAdmin]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        var summary = await handler.Handle(
            CommandFor(inactiveAdmin, role: UserRole.Employee),
            CancellationToken.None);

        Assert.Equal("Employee", summary.Role);
        Assert.False(inactiveAdmin.IsActive);
        Assert.Equal(UserRole.Admin, activeAdmin.Role);
    }

    [Fact]
    public async Task Handle_AllowsActivatingAnotherAdminThenDeactivatingSelf()
    {
        User first = CreateUser(
            "Avery", "Admin", "avery@example.com", "EMP000931", UserRole.Admin);
        User second = CreateUser(
            "Blake", "Admin", "blake@example.com", "EMP000932",
            UserRole.Admin,
            isActive: false);
        var users = new FakeUserRepository([first, second]);
        UpdateUserCommandHandler handler = CreateHandler(users, Engineering);

        await handler.Handle(
            CommandFor(second, isActive: true),
            CancellationToken.None);

        var summary = await handler.Handle(
            CommandFor(first, isActive: false),
            CancellationToken.None);

        Assert.False(summary.IsActive);
        Assert.Equal(1, users.Snapshot().Count(user => user.IsActive && user.Role == UserRole.Admin));
    }
}
