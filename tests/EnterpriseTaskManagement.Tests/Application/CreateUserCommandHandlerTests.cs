using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Features.Users.Commands.CreateUser;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Infrastructure.Authentication;

using EnterpriseTaskManagement.Tests.Support;

namespace EnterpriseTaskManagement.Tests.Application;

/// <summary>
/// Covers the optional provisioning inputs on <see cref="CreateUserCommand"/>.
/// The existing admin-only create-user flow must keep its least-privileged
/// defaults while allowing an administrator to be provisioned with a credential,
/// a role and an initial account status.
/// </summary>
public sealed class CreateUserCommandHandlerTests
{
    private const string Password = "Unit-Test-Password-9";

    private static readonly CallerContext AdminCaller =
        new(Guid.NewGuid(), UserRole.Admin);

    private static readonly CallerContext ManagerCaller =
        new(Guid.NewGuid(), UserRole.Manager);

    private static Department CreateDepartment() =>
        Department.Create("Engineering", "ENG");

    [Fact]
    public async Task Handle_ProvisionsAdminWithHashedPassword()
    {
        var hasher = new PasswordHasher();
        Department department = CreateDepartment();
        var users = new FakeUserRepository();
        var handler = new CreateUserCommandHandler(
            users,
            new FakeDepartmentRepository([department]),
            hasher);

        var summary = await handler.Handle(
            new CreateUserCommand(
                "Test",
                "Admin",
                "test1@gmail.com",
                "EMP000003",
                department.PublicId,
                UserRole.Admin,
                Password,
                Caller: AdminCaller),
            CancellationToken.None);

        Assert.Equal("test1@gmail.com", summary.Email);
        Assert.Equal("EMP000003", summary.EmployeeCode);
        Assert.Equal("Engineering", summary.DepartmentName);
        Assert.True(summary.IsActive);

        User stored = Assert.Single(users.Snapshot());
        Assert.Equal(UserRole.Admin, stored.Role);
        Assert.True(stored.IsActive);
        Assert.False(stored.IsDeleted);
        Assert.True(stored.HasPassword);

        // The stored credential is a self-describing PBKDF2 hash, never plaintext.
        Assert.StartsWith("PBKDF2-SHA256.210000.", stored.PasswordHash, StringComparison.Ordinal);
        Assert.DoesNotContain(Password, stored.PasswordHash!, StringComparison.Ordinal);
        Assert.True(hasher.Verify(Password, stored.PasswordHash!));
    }

    [Fact]
    public async Task Handle_DefaultsToActiveEmployeeWithoutCredential()
    {
        var hasher = new PasswordHasher();
        Department department = CreateDepartment();
        var users = new FakeUserRepository();
        var handler = new CreateUserCommandHandler(
            users,
            new FakeDepartmentRepository([department]),
            hasher);

        await handler.Handle(
            new CreateUserCommand(
                "Ada",
                "Lovelace",
                "ada@example.com",
                "EMP000123",
                department.PublicId,
                Caller: AdminCaller),
            CancellationToken.None);

        User stored = Assert.Single(users.Snapshot());
        Assert.Equal(UserRole.Employee, stored.Role);
        Assert.True(stored.IsActive);
        Assert.False(stored.IsDeleted);
        Assert.False(stored.HasPassword);
    }

    [Fact]
    public async Task Handle_PersistsRequestedRoleAndInactiveStatus()
    {
        var hasher = new PasswordHasher();
        Department department = CreateDepartment();
        var users = new FakeUserRepository();
        var handler = new CreateUserCommandHandler(
            users,
            new FakeDepartmentRepository([department]),
            hasher);

        var summary = await handler.Handle(
            new CreateUserCommand(
                "Grace",
                "Hopper",
                "grace@example.com",
                "EMP000124",
                department.PublicId,
                UserRole.Manager,
                IsActive: false,
                Caller: AdminCaller),
            CancellationToken.None);

        Assert.False(summary.IsActive);
        Assert.Equal("Manager", summary.Role);
        Assert.Null(summary.CreatedAtUtc);

        User stored = Assert.Single(users.Snapshot());
        Assert.Equal(UserRole.Manager, stored.Role);
        Assert.False(stored.IsActive);
    }

    [Fact]
    public async Task Handle_RejectsDuplicateEmail()
    {
        var hasher = new PasswordHasher();
        Department department = CreateDepartment();
        var handler = new CreateUserCommandHandler(
            new FakeUserRepository(),
            new FakeDepartmentRepository([department]),
            hasher);

        await handler.Handle(
            new CreateUserCommand(
                "Ada",
                "Lovelace",
                "ada@example.com",
                "EMP000123",
                department.PublicId,
                Caller: AdminCaller),
            CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new CreateUserCommand(
                "Grace",
                "Hopper",
                "ada@example.com",
                "EMP000124",
                department.PublicId,
                Caller: AdminCaller),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_RejectsDuplicateEmployeeCode()
    {
        var hasher = new PasswordHasher();
        Department department = CreateDepartment();
        var handler = new CreateUserCommandHandler(
            new FakeUserRepository(),
            new FakeDepartmentRepository([department]),
            hasher);

        await handler.Handle(
            new CreateUserCommand(
                "Ada",
                "Lovelace",
                "ada@example.com",
                "EMP000123",
                department.PublicId,
                Caller: AdminCaller),
            CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new CreateUserCommand(
                "Grace",
                "Hopper",
                "grace@example.com",
                "EMP000123",
                department.PublicId,
                Caller: AdminCaller),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_RejectsUnknownDepartment()
    {
        var hasher = new PasswordHasher();
        var handler = new CreateUserCommandHandler(
            new FakeUserRepository(),
            new FakeDepartmentRepository(),
            hasher);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new CreateUserCommand(
                "Ada",
                "Lovelace",
                "ada@example.com",
                "EMP000123",
                Guid.NewGuid(),
                Caller: AdminCaller),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_RejectsInactiveDepartment()
    {
        // An inactive department is being phased out: it must never gain new
        // members, even when the administrator is provisioning the account.
        var hasher = new PasswordHasher();
        Department legacy = Department.Create("Legacy Support", "LEG", null, isActive: false);
        var users = new FakeUserRepository();
        var handler = new CreateUserCommandHandler(
            users,
            new FakeDepartmentRepository([legacy]),
            hasher);

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new CreateUserCommand(
                "Ada",
                "Lovelace",
                "ada@example.com",
                "EMP000125",
                legacy.PublicId,
                Caller: AdminCaller),
            CancellationToken.None));

        Assert.Contains("Inactive departments", error.Message, StringComparison.Ordinal);
        Assert.Empty(users.Snapshot());
    }

    [Fact]
    public async Task Handle_RejectsNonAdminCaller()
    {
        var hasher = new PasswordHasher();
        Department department = CreateDepartment();
        var users = new FakeUserRepository();
        var handler = new CreateUserCommandHandler(
            users,
            new FakeDepartmentRepository([department]),
            hasher);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            new CreateUserCommand(
                "Ada",
                "Lovelace",
                "ada@example.com",
                "EMP000123",
                department.PublicId,
                UserRole.Admin,
                Caller: ManagerCaller),
            CancellationToken.None));

        Assert.Empty(users.Snapshot());
    }

    [Fact]
    public async Task Handle_RejectsMissingCaller()
    {
        var hasher = new PasswordHasher();
        Department department = CreateDepartment();
        var users = new FakeUserRepository();
        var handler = new CreateUserCommandHandler(
            users,
            new FakeDepartmentRepository([department]),
            hasher);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            new CreateUserCommand(
                "Ada",
                "Lovelace",
                "ada@example.com",
                "EMP000123",
                department.PublicId),
            CancellationToken.None));

        Assert.Empty(users.Snapshot());
    }
}
