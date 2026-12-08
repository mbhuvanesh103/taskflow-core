using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Features.Users.Commands.DeleteUser;
using EnterpriseTaskManagement.Application.Features.Users.Commands.UpdateUser;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

using EnterpriseTaskManagement.Tests.Support;

namespace EnterpriseTaskManagement.Tests.Application;

/// <summary>
/// Phase 1 deletion/deactivation safety rules. These exercise the Application
/// handlers directly, so the rules are proven independently of the React UI and
/// of the controller's authorization policy.
/// </summary>
public sealed class UserDeletionSafetyTests
{
    private static readonly Guid DepartmentId = Guid.NewGuid();

    private static User CreateUser(
        string email,
        string employeeCode,
        UserRole role = UserRole.Employee,
        bool isActive = true,
        Guid? departmentId = null) =>
        User.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            FullName.Create("Test", "User"),
            Email.Create(email),
            EmployeeCode.Create(employeeCode),
            departmentId ?? DepartmentId,
            isActive,
            role);

    private static CallerContext CallerFor(User user) =>
        new(user.PublicId, user.Role);

    private static Task<Exception?> CaptureFailure(Task task) =>
        CaptureFailureCore(task);

    private static async Task<Exception?> CaptureFailureCore(Task task)
    {
        try
        {
            await task;
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    [Fact]
    public async Task Admin_CanDeleteEmployee_WithAttributionAndTimestamp()
    {
        var admin = CreateUser("admin@example.com", "EMP001001", UserRole.Admin);
        var employee = CreateUser("employee@example.com", "EMP001002");
        var handler = new DeleteUserCommandHandler(
            new FakeUserRepository([admin, employee]),
            new FakeUnitOfWork());

        DeleteUserResponse response = await handler.Handle(
            new DeleteUserCommand(employee.PublicId.ToString("N"), "Admin User", CallerFor(admin)),
            CancellationToken.None);

        Assert.True(employee.IsDeleted);
        Assert.False(employee.IsActive);
        Assert.Equal("Admin User", employee.DeletedBy);
        Assert.NotNull(employee.DeletedAtUtc);
        Assert.True(employee.DeletedAtUtc > DateTimeOffset.UtcNow.AddMinutes(-1));
        Assert.Contains("deleted", response.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Admin_CanDeleteAnotherAdmin_WhenAnotherActiveAdminRemains()
    {
        var admin = CreateUser("admin.one@example.com", "EMP001011", UserRole.Admin);
        var otherAdmin = CreateUser("admin.two@example.com", "EMP001012", UserRole.Admin);
        var handler = new DeleteUserCommandHandler(
            new FakeUserRepository([admin, otherAdmin]),
            new FakeUnitOfWork());

        await handler.Handle(
            new DeleteUserCommand(otherAdmin.PublicId.ToString("N"), "Admin One", CallerFor(admin)),
            CancellationToken.None);

        Assert.True(otherAdmin.IsDeleted);
        Assert.False(otherAdmin.IsActive);
        Assert.False(admin.IsDeleted);
        Assert.True(admin.IsActive);
    }

    [Fact]
    public async Task Admin_CannotDeleteOwnAccount()
    {
        var admin = CreateUser("self@example.com", "EMP001021", UserRole.Admin);
        var otherAdmin = CreateUser("other.admin@example.com", "EMP001022", UserRole.Admin);
        var handler = new DeleteUserCommandHandler(
            new FakeUserRepository([admin, otherAdmin]),
            new FakeUnitOfWork());

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            new DeleteUserCommand(admin.PublicId.ToString("N"), "Self Admin", CallerFor(admin)),
            CancellationToken.None));

        Assert.False(admin.IsDeleted);
        Assert.True(admin.IsActive);
    }

    [Fact]
    public async Task LastActiveAdmin_CannotBeDeleted()
    {
        var lastAdmin = CreateUser("last.admin@example.com", "EMP001031", UserRole.Admin);
        var caller = new CallerContext(Guid.NewGuid(), UserRole.Admin);
        var handler = new DeleteUserCommandHandler(
            new FakeUserRepository([lastAdmin]),
            new FakeUnitOfWork());

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            new DeleteUserCommand(lastAdmin.PublicId.ToString("N"), "Another Admin", caller),
            CancellationToken.None));

        Assert.False(lastAdmin.IsDeleted);
        Assert.True(lastAdmin.IsActive);
    }

    [Fact]
    public async Task NonAdmin_CannotDeleteUsers()
    {
        var manager = CreateUser("manager@example.com", "EMP001041", UserRole.Manager);
        var employee = CreateUser("target@example.com", "EMP001042");
        var handler = new DeleteUserCommandHandler(
            new FakeUserRepository([manager, employee]),
            new FakeUnitOfWork());

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            new DeleteUserCommand(employee.PublicId.ToString("N"), "Manager User", CallerFor(manager)),
            CancellationToken.None));

        Assert.False(employee.IsDeleted);
    }

    [Fact]
    public async Task RepeatedDelete_IsIdempotent_AndKeepsOriginalAttribution()
    {
        var admin = CreateUser("admin@example.com", "EMP001051", UserRole.Admin);
        var employee = CreateUser("employee@example.com", "EMP001052");
        var handler = new DeleteUserCommandHandler(
            new FakeUserRepository([admin, employee]),
            new FakeUnitOfWork());

        var command = new DeleteUserCommand(
            employee.PublicId.ToString("N"),
            "First Admin",
            CallerFor(admin));

        await handler.Handle(command, CancellationToken.None);
        DateTimeOffset? firstDeletedAt = employee.DeletedAtUtc;

        DeleteUserResponse second = await handler.Handle(
            command with { DeletedBy = "Second Admin" },
            CancellationToken.None);

        Assert.True(employee.IsDeleted);
        Assert.Equal("First Admin", employee.DeletedBy);
        Assert.Equal(firstDeletedAt, employee.DeletedAtUtc);
        Assert.Contains("already", second.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DeletedUser_IsExcludedFromNormalListing_ButStillFoundById()
    {
        var admin = CreateUser("admin@example.com", "EMP001061", UserRole.Admin);
        var employee = CreateUser("employee@example.com", "EMP001062");
        var users = new FakeUserRepository([admin, employee]);
        var handler = new DeleteUserCommandHandler(users, new FakeUnitOfWork());

        await handler.Handle(
            new DeleteUserCommand(employee.PublicId.ToString("N"), "Admin User", CallerFor(admin)),
            CancellationToken.None);

        List<User> listed = await users.GetAllAsync(null, CancellationToken.None);
        User? includingDeleted = await users.GetByPublicIdIncludingDeletedAsync(
            employee.PublicId.ToString("N"),
            CancellationToken.None);

        Assert.DoesNotContain(listed, user => user.PublicId == employee.PublicId);
        Assert.NotNull(includingDeleted);
        Assert.True(includingDeleted!.IsDeleted);
    }

    [Fact]
    public async Task Delete_UnknownUser_ReturnsNotFound()
    {
        var admin = CreateUser("admin@example.com", "EMP001071", UserRole.Admin);
        var handler = new DeleteUserCommandHandler(
            new FakeUserRepository([admin]),
            new FakeUnitOfWork());

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new DeleteUserCommand(Guid.NewGuid().ToString("N"), "Admin User", CallerFor(admin)),
            CancellationToken.None));
    }

    [Fact]
    public async Task ConcurrentAttempts_ToRemoveTheLastTwoAdmins_LeaveOneActiveAdmin()
    {
        var adminA = CreateUser("admin.a@example.com", "EMP001081", UserRole.Admin);
        var adminB = CreateUser("admin.b@example.com", "EMP001082", UserRole.Admin);
        var users = new FakeUserRepository([adminA, adminB]);
        var unitOfWork = new FakeUnitOfWork();

        var handlerA = new DeleteUserCommandHandler(users, unitOfWork);
        var handlerB = new DeleteUserCommandHandler(users, unitOfWork);

        // A removes B while B removes A. Exactly one may succeed; the other must
        // observe that only one active administrator is left and be rejected.
        Task deleteB = handlerA.Handle(
            new DeleteUserCommand(adminB.PublicId.ToString("N"), "Admin A", CallerFor(adminA)),
            CancellationToken.None);

        Task deleteA = handlerB.Handle(
            new DeleteUserCommand(adminA.PublicId.ToString("N"), "Admin B", CallerFor(adminB)),
            CancellationToken.None);

        Exception?[] outcomes = await Task.WhenAll(
            CaptureFailure(deleteB),
            CaptureFailure(deleteA));

        Assert.Single(outcomes, outcome => outcome is null);
        Assert.Single(outcomes, outcome => outcome is ForbiddenAccessException);

        int activeAdmins = users.Snapshot().Count(user =>
            !user.IsDeleted && user.IsActive && user.Role == UserRole.Admin);

        Assert.Equal(1, activeAdmins);
    }

    [Fact]
    public async Task LastActiveAdmin_CannotBeDeactivated()
    {
        Department department = Department.Create("Engineering", "ENG");
        var admin = CreateUser(
            "last.admin@example.com",
            "EMP001091",
            UserRole.Admin,
            departmentId: department.PublicId);

        var handler = new UpdateUserCommandHandler(
            new FakeUserRepository([admin]),
            new FakeDepartmentRepository([department]),
            new FakeUnitOfWork());

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            new UpdateUserCommand(
                admin.PublicId.ToString("N"),
                "Test",
                "Admin",
                "last.admin@example.com",
                department.PublicId,
                IsActive: false,
                Caller: CallerFor(admin)),
            CancellationToken.None));

        Assert.True(admin.IsActive);
        Assert.False(admin.IsDeleted);
    }

    [Fact]
    public async Task Admin_CanBeDeactivated_WhenAnotherActiveAdminRemains()
    {
        Department department = Department.Create("Engineering", "ENG");
        var admin = CreateUser(
            "admin.one@example.com",
            "EMP001101",
            UserRole.Admin,
            departmentId: department.PublicId);
        var otherAdmin = CreateUser(
            "admin.two@example.com",
            "EMP001102",
            UserRole.Admin,
            departmentId: department.PublicId);

        var handler = new UpdateUserCommandHandler(
            new FakeUserRepository([admin, otherAdmin]),
            new FakeDepartmentRepository([department]),
            new FakeUnitOfWork());

        var summary = await handler.Handle(
            new UpdateUserCommand(
                otherAdmin.PublicId.ToString("N"),
                "Test",
                "User",
                "admin.two@example.com",
                department.PublicId,
                IsActive: false,
                Caller: CallerFor(admin)),
            CancellationToken.None);

        Assert.False(otherAdmin.IsActive);
        Assert.True(admin.IsActive);
        Assert.Equal("Admin", summary.Role);
        Assert.False(summary.IsActive);
    }

    [Fact]
    public async Task ConcurrentDeactivations_OfTheLastTwoAdmins_LeaveOneActiveAdmin()
    {
        Department department = Department.Create("Engineering", "ENG");
        var adminA = CreateUser(
            "admin.a@example.com",
            "EMP001111",
            UserRole.Admin,
            departmentId: department.PublicId);
        var adminB = CreateUser(
            "admin.b@example.com",
            "EMP001112",
            UserRole.Admin,
            departmentId: department.PublicId);
        var users = new FakeUserRepository([adminA, adminB]);
        var unitOfWork = new FakeUnitOfWork();
        var departments = new FakeDepartmentRepository([department]);

        var handlerA = new UpdateUserCommandHandler(users, departments, unitOfWork);
        var handlerB = new UpdateUserCommandHandler(users, departments, unitOfWork);

        // A deactivates B while B deactivates A. The locking read serializes the
        // two requests, so the second sees that only one active administrator is
        // left and is rejected.
        Task deactivateB = handlerA.Handle(
            new UpdateUserCommand(
                adminB.PublicId.ToString("N"),
                "Test",
                "User",
                "admin.b@example.com",
                department.PublicId,
                IsActive: false,
                Caller: CallerFor(adminA)),
            CancellationToken.None);

        Task deactivateA = handlerB.Handle(
            new UpdateUserCommand(
                adminA.PublicId.ToString("N"),
                "Test",
                "User",
                "admin.a@example.com",
                department.PublicId,
                IsActive: false,
                Caller: CallerFor(adminB)),
            CancellationToken.None);

        Exception?[] outcomes = await Task.WhenAll(
            CaptureFailure(deactivateB),
            CaptureFailure(deactivateA));

        Assert.Single(outcomes, outcome => outcome is null);
        Assert.Single(outcomes, outcome => outcome is ForbiddenAccessException);

        int activeAdmins = users.Snapshot().Count(user =>
            !user.IsDeleted && user.IsActive && user.Role == UserRole.Admin);

        Assert.Equal(1, activeAdmins);
    }
}
