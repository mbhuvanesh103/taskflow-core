using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Entities.Users;
using EnterpriseTaskManagement.Tests.Support;

namespace EnterpriseTaskManagement.Tests.Application;

/// <summary>
/// Task visibility and write ownership are derived from the caller's validated
/// role and public id. These tests pin the matrix: an Admin sees everything, a
/// Manager sees tasks in projects they lead, and an Employee sees only tasks
/// assigned to themselves. Reads outside the scope answer 404, writes answer 403.
/// </summary>
public sealed class TaskAccessServiceTests
{
    private static readonly Guid ManagerId = Guid.NewGuid();
    private static readonly Guid OtherManagerId = Guid.NewGuid();
    private static readonly Guid EmployeeId = Guid.NewGuid();
    private static readonly Guid OtherEmployeeId = Guid.NewGuid();

    private static readonly CallerContext Admin = new(Guid.NewGuid(), UserRole.Admin);
    private static readonly CallerContext Manager = new(ManagerId, UserRole.Manager);
    private static readonly CallerContext OtherManager = new(OtherManagerId, UserRole.Manager);
    private static readonly CallerContext Employee = new(EmployeeId, UserRole.Employee);

    private static Project NewProject(string code, Guid managerId) =>
        Project.Create($"Project {code}", code, Guid.NewGuid(), managerId);

    private static TaskItem NewTask(Project project, Guid? assignee = null) =>
        TaskItem.Create("Do the work", project.PublicId, assignedUserId: assignee);

    private static TaskAccessService CreateService(
        Project project,
        TaskItem task,
        out FakeTaskRepository tasks,
        out FakeProjectRepository projects)
    {
        tasks = new FakeTaskRepository([task]);
        projects = new FakeProjectRepository([project]);
        return new TaskAccessService(tasks, projects);
    }

    [Fact]
    public async Task Admin_CanReadAndManageAnyTask()
    {
        Project project = NewProject("APOLLO", OtherManagerId);
        TaskItem task = NewTask(project, OtherEmployeeId);

        TaskAccessService service = CreateService(project, task, out _, out _);

        TaskItem visible = await service.GetVisibleTaskAsync(task.PublicId.ToString("N"), Admin, default);
        TaskItem manageable = await service.GetManageableTaskAsync(task.PublicId.ToString("N"), Admin, default);

        Assert.Same(task, visible);
        Assert.Same(task, manageable);
    }

    [Fact]
    public async Task Manager_CanReadAndManageTaskInLedProject()
    {
        Project project = NewProject("APOLLO", ManagerId);
        TaskItem task = NewTask(project, EmployeeId);

        TaskAccessService service = CreateService(project, task, out _, out _);

        Assert.Same(task, await service.GetVisibleTaskAsync(
            task.PublicId.ToString("N"), Manager, default));
        Assert.Same(task, await service.GetManageableTaskAsync(
            task.PublicId.ToString("N"), Manager, default));
    }

    [Fact]
    public async Task Manager_CannotReadTaskInAnotherManagersProject()
    {
        Project project = NewProject("APOLLO", OtherManagerId);
        TaskItem task = NewTask(project, EmployeeId);

        TaskAccessService service = CreateService(project, task, out _, out _);

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.GetVisibleTaskAsync(task.PublicId.ToString("N"), Manager, default));
    }

    [Fact]
    public async Task Manager_CannotManageTaskInAnotherManagersProject()
    {
        Project project = NewProject("APOLLO", OtherManagerId);
        TaskItem task = NewTask(project, EmployeeId);

        TaskAccessService service = CreateService(project, task, out _, out _);

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => service.GetManageableTaskAsync(task.PublicId.ToString("N"), Manager, default));
    }

    [Fact]
    public async Task Employee_CanReadOwnAssignedTaskButNotManageIt()
    {
        Project project = NewProject("APOLLO", ManagerId);
        TaskItem task = NewTask(project, EmployeeId);

        TaskAccessService service = CreateService(project, task, out _, out _);

        Assert.Same(task, await service.GetVisibleTaskAsync(
            task.PublicId.ToString("N"), Employee, default));

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => service.GetManageableTaskAsync(task.PublicId.ToString("N"), Employee, default));
    }

    [Fact]
    public async Task Employee_CannotReadTaskAssignedToSomebodyElse()
    {
        Project project = NewProject("APOLLO", ManagerId);
        TaskItem task = NewTask(project, OtherEmployeeId);

        TaskAccessService service = CreateService(project, task, out _, out _);

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.GetVisibleTaskAsync(task.PublicId.ToString("N"), Employee, default));
    }

    [Fact]
    public async Task Employee_CannotReadUnassignedTask()
    {
        Project project = NewProject("APOLLO", ManagerId);
        TaskItem task = NewTask(project);

        TaskAccessService service = CreateService(project, task, out _, out _);

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.GetVisibleTaskAsync(task.PublicId.ToString("N"), Employee, default));
    }

    [Theory]
    [InlineData("not-a-guid")]
    [InlineData("00000000000000000000000000000000")]
    public async Task UnknownOrMalformedTaskId_AnswersNotFound(string publicId)
    {
        Project project = NewProject("APOLLO", ManagerId);
        TaskItem task = NewTask(project);

        TaskAccessService service = CreateService(project, task, out _, out _);

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.GetVisibleTaskAsync(publicId, Admin, default));
        await Assert.ThrowsAsync<NotFoundException>(
            () => service.GetManageableTaskAsync(publicId, Admin, default));
    }

    [Fact]
    public async Task VisibleReadOfUnknownTask_AnswersNotFound()
    {
        Project project = NewProject("APOLLO", ManagerId);
        TaskItem task = NewTask(project);

        TaskAccessService service = CreateService(project, task, out _, out _);

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.GetVisibleTaskAsync(Guid.NewGuid().ToString("N"), Admin, default));
    }

    [Fact]
    public async Task ManageableProject_AllowsAdminAndLeadingManager()
    {
        Project project = NewProject("APOLLO", ManagerId);
        TaskItem task = NewTask(project);

        TaskAccessService service = CreateService(project, task, out _, out _);

        Assert.Same(project, await service.GetManageableProjectAsync(project.PublicId, Admin, default));
        Assert.Same(project, await service.GetManageableProjectAsync(project.PublicId, Manager, default));
    }

    [Fact]
    public async Task ManageableProject_RejectsEmployeeAndOtherManager()
    {
        Project project = NewProject("APOLLO", ManagerId);
        TaskItem task = NewTask(project);

        TaskAccessService service = CreateService(project, task, out _, out _);

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => service.GetManageableProjectAsync(project.PublicId, Employee, default));
        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => service.GetManageableProjectAsync(project.PublicId, OtherManager, default));
    }

    [Fact]
    public async Task ManageableProject_UnknownIdAnswersNotFound()
    {
        Project project = NewProject("APOLLO", ManagerId);
        TaskItem task = NewTask(project);

        TaskAccessService service = CreateService(project, task, out _, out _);

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.GetManageableProjectAsync(Guid.NewGuid(), Admin, default));
    }
}
