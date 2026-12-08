using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Features.Departments.Commands.CreateDepartment;
using EnterpriseTaskManagement.Application.Features.Departments.Commands.DeleteDepartment;
using EnterpriseTaskManagement.Application.Features.Departments.Commands.UpdateDepartment;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

using EnterpriseTaskManagement.Tests.Support;

namespace EnterpriseTaskManagement.Tests.Application;

/// <summary>
/// Covers the department write use cases: creation and update must block
/// duplicate codes and duplicate names, deletion must refuse to orphan members
/// or projects, and soft deletion must keep audit attribution. Reassignment is
/// always an explicit operation, never a silent side effect of a delete.
/// </summary>
public sealed class DepartmentLifecycleTests
{
    private const string Actor = "admin@example.com";

    private static User CreateUser(string employeeCode, Guid departmentId) =>
        User.Rehydrate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            FullName.Create("Test", "User"),
            Email.Create($"{employeeCode.ToLowerInvariant()}@example.com"),
            EmployeeCode.Create(employeeCode),
            departmentId,
            true,
            UserRole.Employee);

    private static int _projectCounter;

    private static Project CreateProject(Guid departmentId) =>
        Project.Create(
            "Apollo",
            $"APL-{++_projectCounter:D4}",
            departmentId,
            Guid.NewGuid());

    private static DeleteDepartmentCommandHandler CreateDeleteHandler(
        FakeDepartmentRepository departments,
        FakeUserRepository users,
        FakeProjectRepository projects) =>
        new(departments, users, projects);

    [Fact]
    public async Task Handle_CreateTrimsAndReturnsSummary()
    {
        var departments = new FakeDepartmentRepository();
        var handler = new CreateDepartmentCommandHandler(departments);

        var summary = await handler.Handle(
            new CreateDepartmentCommand("Engineering", "eng-01", "  Builds things  "),
            CancellationToken.None);

        Assert.Equal("Engineering", summary.Name);
        Assert.Equal("ENG-01", summary.Code);
        Assert.True(summary.IsActive);

        Department stored = Assert.Single(departments.Snapshot());
        Assert.True(stored.IsActive);
        Assert.False(stored.IsDeleted);
    }

    [Fact]
    public async Task Handle_CreateRejectsDuplicateCode()
    {
        var existing = Department.Create("Engineering", "ENG");
        var departments = new FakeDepartmentRepository([existing]);
        var handler = new CreateDepartmentCommandHandler(departments);

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new CreateDepartmentCommand("Something Else", "ENG", null),
            CancellationToken.None));

        Assert.Equal("Department", error.EntityName);
        Assert.Equal("code", error.Field);
        _ = Assert.Single(departments.Snapshot());
    }

    [Fact]
    public async Task Handle_CreateRejectsDuplicateNameCaseInsensitive()
    {
        var existing = Department.Create("Engineering", "ENG");
        var departments = new FakeDepartmentRepository([existing]);
        var handler = new CreateDepartmentCommandHandler(departments);

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new CreateDepartmentCommand("engineering", "NEWCODE", null),
            CancellationToken.None));

        Assert.Equal("Department", error.EntityName);
        Assert.Equal("name", error.Field);
        _ = Assert.Single(departments.Snapshot());
    }

    [Fact]
    public async Task Handle_CreateIgnoresSoftDeletedDuplicates()
    {
        var deleted = Department.Create("Engineering", "ENG");
        deleted.Delete(Actor);
        var departments = new FakeDepartmentRepository([deleted]);
        var handler = new CreateDepartmentCommandHandler(departments);

        var summary = await handler.Handle(
            new CreateDepartmentCommand("Engineering", "ENG", null),
            CancellationToken.None);

        Assert.Equal(2, departments.Snapshot().Count);
        Assert.False(summary.PublicId == Guid.Empty);
    }

    [Fact]
    public async Task Handle_UpdateAppliesChangesAndReturnsSummary()
    {
        var engineering = Department.Create("Engineering", "ENG", "Builds things");
        var departments = new FakeDepartmentRepository([engineering]);
        var handler = new UpdateDepartmentCommandHandler(departments);

        var summary = await handler.Handle(
            new UpdateDepartmentCommand(
                engineering.PublicId.ToString(),
                "Platform Engineering",
                "PLAT",
                "Owns the platform",
                false),
            CancellationToken.None);

        Assert.Equal("Platform Engineering", summary.Name);
        Assert.Equal("PLAT", summary.Code);
        Assert.False(summary.IsActive);
        Assert.Equal("Owns the platform", engineering.Description);
    }

    [Fact]
    public async Task Handle_UpdateAllowsKeepingOwnNameAndCode()
    {
        var engineering = Department.Create("Engineering", "ENG");
        Department other = Department.Create("Sales", "SAL");
        var departments = new FakeDepartmentRepository([engineering, other]);
        var handler = new UpdateDepartmentCommandHandler(departments);

        // Same values with different casing still count as "keeping its own
        // identity" and must not trigger the duplicate guards.
        var summary = await handler.Handle(
            new UpdateDepartmentCommand(
                engineering.PublicId.ToString(),
                "ENGINEERING",
                "eng",
                null,
                true),
            CancellationToken.None);

        Assert.Equal("ENGINEERING", summary.Name);
        Assert.Equal("ENG", summary.Code);
    }

    [Fact]
    public async Task Handle_UpdateRejectsDuplicateNameOfAnotherDepartment()
    {
        var engineering = Department.Create("Engineering", "ENG");
        Department sales = Department.Create("Sales", "SAL");
        var departments = new FakeDepartmentRepository([engineering, sales]);
        var handler = new UpdateDepartmentCommandHandler(departments);

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new UpdateDepartmentCommand(engineering.PublicId.ToString(), "sales", "ENG", null, true),
            CancellationToken.None));

        Assert.Equal("name", error.Field);
        Assert.Equal("Engineering", engineering.Name);
    }

    [Fact]
    public async Task Handle_UpdateRejectsDuplicateCodeOfAnotherDepartment()
    {
        var engineering = Department.Create("Engineering", "ENG");
        Department sales = Department.Create("Sales", "SAL");
        var departments = new FakeDepartmentRepository([engineering, sales]);
        var handler = new UpdateDepartmentCommandHandler(departments);

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new UpdateDepartmentCommand(engineering.PublicId.ToString(), "Engineering", "SAL", null, true),
            CancellationToken.None));

        Assert.Equal("code", error.Field);
        Assert.Equal("ENG", engineering.Code);
    }

    [Fact]
    public async Task Handle_UpdateRejectsUnknownPublicId()
    {
        var departments = new FakeDepartmentRepository([Department.Create("Engineering", "ENG")]);
        var handler = new UpdateDepartmentCommandHandler(departments);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new UpdateDepartmentCommand(
                Guid.NewGuid().ToString(),
                "Platform Engineering",
                "PLAT",
                null,
                true),
            CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new UpdateDepartmentCommand(
                "not-a-guid",
                "Platform Engineering",
                "PLAT",
                null,
                true),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_DeleteSoftDeletesEmptyDepartmentWithAttribution()
    {
        var engineering = Department.Create("Engineering", "ENG");
        var departments = new FakeDepartmentRepository([engineering]);
        var handler = CreateDeleteHandler(departments, new FakeUserRepository(), new FakeProjectRepository());

        var response = await handler.Handle(
            new DeleteDepartmentCommand(engineering.PublicId.ToString(), Actor),
            CancellationToken.None);

        Assert.Equal(engineering.PublicId.ToString(), response.PublicId);
        Assert.True(engineering.IsDeleted);
        Assert.Equal(Actor, engineering.DeletedBy);
        Assert.False(engineering.IsActive);
        // The public id look-up keeps excluding soft-deleted rows.
        Assert.Null(await departments.GetByPublicIdAsync(engineering.PublicId, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_DeleteBlockedByMembers()
    {
        var engineering = Department.Create("Engineering", "ENG");
        User member = CreateUser("EMP000101", engineering.PublicId);
        var departments = new FakeDepartmentRepository([engineering]);
        var handler = CreateDeleteHandler(
            departments,
            new FakeUserRepository([member]),
            new FakeProjectRepository());

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new DeleteDepartmentCommand(engineering.PublicId.ToString(), Actor),
            CancellationToken.None));

        Assert.Contains("member(s)", error.Message, StringComparison.Ordinal);
        Assert.False(engineering.IsDeleted);
        _ = Assert.Single(departments.Snapshot());
    }

    [Fact]
    public async Task Handle_DeleteBlockedByProjects()
    {
        var engineering = Department.Create("Engineering", "ENG");
        Project apollo = CreateProject(engineering.PublicId);
        var departments = new FakeDepartmentRepository([engineering]);
        var handler = CreateDeleteHandler(
            departments,
            new FakeUserRepository(),
            new FakeProjectRepository([apollo]));

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new DeleteDepartmentCommand(engineering.PublicId.ToString(), Actor),
            CancellationToken.None));

        Assert.Contains("project(s)", error.Message, StringComparison.Ordinal);
        Assert.False(engineering.IsDeleted);
    }

    [Fact]
    public async Task Handle_DeleteBlockedByMembersAndProjectsReportsBoth()
    {
        var engineering = Department.Create("Engineering", "ENG");
        User member = CreateUser("EMP000101", engineering.PublicId);
        Project apollo = CreateProject(engineering.PublicId);
        var departments = new FakeDepartmentRepository([engineering]);
        var handler = CreateDeleteHandler(
            departments,
            new FakeUserRepository([member]),
            new FakeProjectRepository([apollo]));

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new DeleteDepartmentCommand(engineering.PublicId.ToString(), Actor),
            CancellationToken.None));

        Assert.Contains("1 member(s) and 1 project(s)", error.Message, StringComparison.Ordinal);
        Assert.False(engineering.IsDeleted);
    }

    [Fact]
    public async Task Handle_DeleteBlockedByDeactivatedMemberButNotInvisibleCounts()
    {
        // A deactivated (but not deleted) user still references the department,
        // so deletion stays blocked even though the member is not active.
        var engineering = Department.Create("Engineering", "ENG");
        User deactivated = CreateUser("EMP000101", engineering.PublicId);
        deactivated.Deactivate();
        var departments = new FakeDepartmentRepository([engineering]);
        var handler = CreateDeleteHandler(
            departments,
            new FakeUserRepository([deactivated]),
            new FakeProjectRepository());

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new DeleteDepartmentCommand(engineering.PublicId.ToString(), Actor),
            CancellationToken.None));

        Assert.Contains("member(s)", error.Message, StringComparison.Ordinal);
        Assert.False(engineering.IsDeleted);
    }

    [Fact]
    public async Task Handle_DeleteCountsIgnoreSoftDeletedUsersAndProjects()
    {
        var engineering = Department.Create("Engineering", "ENG");
        User deletedMember = CreateUser("EMP000101", engineering.PublicId);
        deletedMember.Delete(Actor);
        Project deletedProject = CreateProject(engineering.PublicId);
        deletedProject.Delete(Actor);
        var departments = new FakeDepartmentRepository([engineering]);
        var handler = CreateDeleteHandler(
            departments,
            new FakeUserRepository([deletedMember]),
            new FakeProjectRepository([deletedProject]));

        var response = await handler.Handle(
            new DeleteDepartmentCommand(engineering.PublicId.ToString(), Actor),
            CancellationToken.None);

        Assert.True(engineering.IsDeleted);
        Assert.Equal(Actor, engineering.DeletedBy);
    }

    [Fact]
    public async Task Handle_DeleteRejectsUnknownPublicId()
    {
        var departments = new FakeDepartmentRepository([Department.Create("Engineering", "ENG")]);
        var handler = CreateDeleteHandler(departments, new FakeUserRepository(), new FakeProjectRepository());

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new DeleteDepartmentCommand(Guid.NewGuid().ToString(), Actor),
            CancellationToken.None));
    }
}
