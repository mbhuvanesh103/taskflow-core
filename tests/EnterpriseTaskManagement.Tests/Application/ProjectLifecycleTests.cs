using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.DeleteProject;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;
using EnterpriseTaskManagement.Domain.Entities.Departments;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Domain.ValueObjects;

using EnterpriseTaskManagement.Tests.Support;

namespace EnterpriseTaskManagement.Tests.Application;

/// <summary>
/// Covers the project write use cases: a Manager always leads the projects they
/// create and may only change the projects they lead; duplicate codes are
/// rejected; terminal statuses are final even for an administrator; deletion is
/// refused while the project still carries tasks and stays soft with audit
/// attribution. Reassignment of tasks is never a silent side effect.
/// </summary>
public sealed class ProjectLifecycleTests
{
    private const string Actor = "admin@example.com";

    private static readonly CallerContext AdminCaller =
        new(Guid.NewGuid(), UserRole.Admin);

    private static readonly CallerContext ManagerCaller =
        new(Guid.NewGuid(), UserRole.Manager);

    private static readonly Department Engineering = Department.Create("Engineering", "ENG");

    private static int _counter;

    private static User CreateUser(Guid publicId) =>
        User.Rehydrate(
            Guid.NewGuid(),
            publicId,
            FullName.Create("Test", "Manager"),
            Email.Create($"{publicId:N}@example.com"),
            EmployeeCode.Create($"EMP{_counter++:D6}"),
            Guid.Empty,
            true,
            UserRole.Manager);

    private static Project CreateProject(
        Guid departmentId,
        Guid managerId,
        ProjectStatus status = ProjectStatus.Planned) =>
        Project.Create($"Project {_counter}", $"PRJ-000{_counter++}", departmentId, managerId, status: status);

    [Fact]
    public async Task Handle_ManagerCallerAlwaysLeadsTheNewProject()
    {
        var projects = new FakeProjectRepository();
        var departments = new FakeDepartmentRepository([Engineering]);
        var users = new FakeUserRepository([CreateUser(ManagerCaller.PublicId)]);
        var handler = new CreateProjectCommandHandler(projects, departments, users);

        var summary = await handler.Handle(new CreateProjectCommand(
            "Apollo",
            "APOLLO",
            Engineering.PublicId,
            Guid.NewGuid(),
            null,
            "Planned",
            null,
            null,
            ManagerCaller),
            CancellationToken.None);

        Assert.Equal(ManagerCaller.PublicId, summary.ManagerId);
    }

    [Fact]
    public async Task Handle_AdminCallerCreatesProjectForRequestedManager()
    {
        Guid managerId = Guid.NewGuid();
        var projects = new FakeProjectRepository();
        var departments = new FakeDepartmentRepository([Engineering]);
        var users = new FakeUserRepository([CreateUser(managerId)]);
        var handler = new CreateProjectCommandHandler(projects, departments, users);

        var summary = await handler.Handle(new CreateProjectCommand(
            "Apollo",
            "APOLLO",
            Engineering.PublicId,
            managerId,
            null,
            "Planned",
            null,
            null,
            AdminCaller),
            CancellationToken.None);

        Assert.Equal(managerId, summary.ManagerId);
    }

    [Fact]
    public async Task Handle_CreateRejectsUnknownManagerAndDepartment()
    {
        var projects = new FakeProjectRepository();
        var departments = new FakeDepartmentRepository([Engineering]);
        var users = new FakeUserRepository();
        var create = new CreateProjectCommandHandler(projects, departments, users);

        await Assert.ThrowsAsync<NotFoundException>(() => create.Handle(new CreateProjectCommand(
            "Apollo", "APOLLO", Guid.NewGuid(), ManagerCaller.PublicId, null, "Planned", null, null, AdminCaller),
            CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => create.Handle(new CreateProjectCommand(
            "Apollo", "APOLLO", Engineering.PublicId, Guid.NewGuid(), null, "Planned", null, null, AdminCaller),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_CreateRejectsDuplicateCode()
    {
        var existing = Project.Create("Apollo", "APOLLO", Guid.NewGuid(), Guid.NewGuid());
        var projects = new FakeProjectRepository([existing]);
        var departments = new FakeDepartmentRepository([Engineering]);
        var users = new FakeUserRepository([CreateUser(ManagerCaller.PublicId)]);
        var handler = new CreateProjectCommandHandler(projects, departments, users);

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new CreateProjectCommand(
                "Different",
                "APOLLO",
                Engineering.PublicId,
                ManagerCaller.PublicId,
                null,
                "Planned",
                null,
                null,
                ManagerCaller),
            CancellationToken.None));

        Assert.Equal("Project", error.EntityName);
        Assert.Equal("code", error.Field);
        _ = Assert.Single(projects.Snapshot());
    }

    [Fact]
    public async Task Handle_UpdateAppliesChangesForLeadingManager()
    {
        Guid managerId = ManagerCaller.PublicId;
        var project = CreateProject(Engineering.PublicId, managerId);
        var departments = new FakeDepartmentRepository([Engineering]);
        var users = new FakeUserRepository([CreateUser(managerId)]);
        var handler = new UpdateProjectCommandHandler(
            new FakeProjectRepository([project]),
            departments,
            users);

        DateTimeOffset start = DateTimeOffset.UtcNow.AddDays(-3);
        DateTimeOffset targetEnd = DateTimeOffset.UtcNow.AddDays(30);
        var summary = await handler.Handle(new UpdateProjectCommand(
            project.PublicId.ToString(),
            "Apollo Renamed",
            "APOLLO",
            Engineering.PublicId,
            Guid.NewGuid(),
            "New description",
            "Active",
            start,
            targetEnd,
            ManagerCaller),
            CancellationToken.None);

        Assert.Equal("Apollo Renamed", summary.Name);
        Assert.Equal("Active", summary.Status);
        Assert.True(summary.TargetEndDateUtc == targetEnd);
        // A Manager can never hand the project away: the manager stays.
        Assert.Equal(managerId, project.ManagerId);
        Assert.Equal(ProjectStatus.Active, project.Status);
    }

    [Fact]
    public async Task Handle_AdminUpdateCanReassignManager()
    {
        Project project = CreateProject(Engineering.PublicId, ManagerCaller.PublicId);
        Guid newManagerId = Guid.NewGuid();
        var departments = new FakeDepartmentRepository([Engineering]);
        var users = new FakeUserRepository([CreateUser(ManagerCaller.PublicId), CreateUser(newManagerId)]);
        var handler = new UpdateProjectCommandHandler(
            new FakeProjectRepository([project]),
            departments,
            users);

        var summary = await handler.Handle(new UpdateProjectCommand(
            project.PublicId.ToString(),
            project.Name,
            project.Code,
            Engineering.PublicId,
            newManagerId,
            null,
            "Planned",
            null,
            null,
            AdminCaller),
            CancellationToken.None);

        Assert.Equal(newManagerId, summary.ManagerId);
        Assert.Equal(newManagerId, project.ManagerId);
    }

    [Fact]
    public async Task Handle_UpdateRejectsManagerOfAnotherProject()
    {
        Guid otherManagerId = Guid.NewGuid();
        Project project = CreateProject(Engineering.PublicId, otherManagerId);
        var users = new FakeUserRepository([CreateUser(otherManagerId)]);
        var handler = new UpdateProjectCommandHandler(
            new FakeProjectRepository([project]),
            new FakeDepartmentRepository([Engineering]),
            users);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            new UpdateProjectCommand(
                project.PublicId.ToString(),
                project.Name,
                project.Code,
                Engineering.PublicId,
                otherManagerId,
                null,
                "Planned",
                null,
                null,
                ManagerCaller),
            CancellationToken.None));

        // Nothing changed on the project the caller does not lead.
        Assert.Equal("Planned", project.Status.ToString());
    }

    [Fact]
    public async Task Handle_UpdateRejectsDuplicateCodeOfAnotherProject()
    {
        Project first = CreateProject(Engineering.PublicId, Guid.NewGuid());
        Project second = CreateProject(Engineering.PublicId, Guid.NewGuid());
        var users = new FakeUserRepository([CreateUser(second.ManagerId)]);
        var handler = new UpdateProjectCommandHandler(
            new FakeProjectRepository([first, second]),
            new FakeDepartmentRepository([Engineering]),
            users);

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new UpdateProjectCommand(
                second.PublicId.ToString(),
                second.Name,
                first.Code,
                Engineering.PublicId,
                second.ManagerId,
                null,
                "Planned",
                null,
                null,
                AdminCaller),
            CancellationToken.None));

        Assert.Equal("code", error.Field);
    }

    [Fact]
    public async Task Handle_UpdateRejectsUnknownProject()
    {
        var handler = new UpdateProjectCommandHandler(
            new FakeProjectRepository(),
            new FakeDepartmentRepository(),
            new FakeUserRepository());

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new UpdateProjectCommand(
                Guid.NewGuid().ToString(),
                "X", "XYZ", Guid.NewGuid(), Guid.NewGuid(), null, "Planned", null, null, AdminCaller),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_UpdateRejectsStatusChangeOnTerminalProject()
    {
        // The domain treats Completed and Cancelled as terminal. Only the use
        // case knows the transition, so it must reject it before persisting.
        Project closed = CreateProject(
            Engineering.PublicId,
            Guid.NewGuid(),
            ProjectStatus.Completed);
        var handler = new UpdateProjectCommandHandler(
            new FakeProjectRepository([closed]),
            new FakeDepartmentRepository([Engineering]),
            new FakeUserRepository());

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new UpdateProjectCommand(
                closed.PublicId.ToString(),
                closed.Name,
                closed.Code,
                Engineering.PublicId,
                closed.ManagerId,
                null,
                "Active",
                null,
                null,
                AdminCaller),
            CancellationToken.None));

        Assert.Contains("can no longer change", error.Message, StringComparison.Ordinal);
        Assert.Equal(ProjectStatus.Completed, closed.Status);
    }

    [Fact]
    public async Task Handle_UpdateAllowsSavingTerminalStatusUnchanged()
    {
        Project closed = CreateProject(
            Engineering.PublicId,
            Guid.NewGuid(),
            ProjectStatus.Completed);
        var handler = new UpdateProjectCommandHandler(
            new FakeProjectRepository([closed]),
            new FakeDepartmentRepository([Engineering]),
            new FakeUserRepository([CreateUser(closed.ManagerId)]));

        var summary = await handler.Handle(new UpdateProjectCommand(
            closed.PublicId.ToString(),
            closed.Name,
            closed.Code,
            closed.DepartmentId,
            closed.ManagerId,
            null,
            "Completed",
            null,
            null,
            AdminCaller),
            CancellationToken.None);

        Assert.Equal("Completed", summary.Status);
    }

    [Fact]
    public async Task Handle_DeleteBlockedWhileProjectHasTasks()
    {
        Guid managerId = ManagerCaller.PublicId;
        var project = CreateProject(Guid.NewGuid(), managerId);
        TaskItem open = TaskItem.Create("Write the runbook", project.PublicId);
        var projects = new FakeProjectRepository([project]);
        var handler = new DeleteProjectCommandHandler(projects, new FakeTaskRepository([open]));

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new DeleteProjectCommand(project.PublicId.ToString(), Actor, ManagerCaller),
            CancellationToken.None));

        Assert.Contains("task(s)", error.Message, StringComparison.Ordinal);
        Assert.False(project.IsDeleted);
        _ = Assert.Single(projects.Snapshot());
    }

    [Fact]
    public async Task Handle_DeleteSupportsManagerWhoLeadsTheProject()
    {
        Guid managerId = ManagerCaller.PublicId;
        var project = CreateProject(Guid.NewGuid(), managerId);
        var projects = new FakeProjectRepository([project]);
        var handler = new DeleteProjectCommandHandler(projects, new FakeTaskRepository());

        var response = await handler.Handle(
            new DeleteProjectCommand(project.PublicId.ToString(), Actor, ManagerCaller),
            CancellationToken.None);

        Assert.Equal(project.PublicId, response.PublicId);
        Assert.True(project.IsDeleted);
        Assert.Equal(Actor, project.DeletedBy);
        // An open project is cancelled on deletion, never physically removed.
        Assert.Equal(ProjectStatus.Cancelled, project.Status);
    }

    [Fact]
    public async Task Handle_DeleteRejectsManagerWhoDoesNotLeadTheProject()
    {
        Project project = CreateProject(Guid.NewGuid(), Guid.NewGuid());
        var projects = new FakeProjectRepository([project]);
        var handler = new DeleteProjectCommandHandler(projects, new FakeTaskRepository());

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            new DeleteProjectCommand(project.PublicId.ToString(), Actor, ManagerCaller),
            CancellationToken.None));

        Assert.False(project.IsDeleted);
    }

    [Fact]
    public async Task Handle_DeleteCountsIgnoreDeletedTasks()
    {
        var project = CreateProject(Guid.NewGuid(), Guid.NewGuid());
        TaskItem deleted = TaskItem.Create("Gone", project.PublicId);
        deleted.Delete(Actor);
        var projects = new FakeProjectRepository([project]);
        var handler = new DeleteProjectCommandHandler(
            projects,
            new FakeTaskRepository([deleted]));

        var response = await handler.Handle(
            new DeleteProjectCommand(project.PublicId.ToString(), Actor, AdminCaller),
            CancellationToken.None);

        Assert.True(project.IsDeleted);
        Assert.Equal(Actor, project.DeletedBy);
    }
}
