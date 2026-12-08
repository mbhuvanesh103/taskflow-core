using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Features.Notifications.Queries.GetNotifications;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Entities.Users;

using EnterpriseTaskManagement.Tests.Support;

namespace EnterpriseTaskManagement.Tests.Application;

/// <summary>
/// Notifications are derived, never stored: overdue tasks, tasks due within 24
/// hours and open projects past their target end. The caller's scope decides
/// what can appear and windows are disjoint, so no task is reported twice.
/// </summary>
public sealed class NotificationQueryTests
{
    private static readonly CallerContext AdminCaller =
        new(Guid.NewGuid(), UserRole.Admin);

    private static readonly Guid ManagerId = Guid.NewGuid();

    private static readonly CallerContext ManagerCaller =
        new(ManagerId, UserRole.Manager);

    private static readonly Guid OtherManagerId = Guid.NewGuid();

    private static readonly Guid EmployeeId = Guid.NewGuid();

    private static readonly CallerContext EmployeeCaller =
        new(EmployeeId, UserRole.Employee);

    private static Project CreateProject(
        Guid? managerId = null,
        ProjectStatus status = ProjectStatus.Planned,
        DateTimeOffset? targetEndDateUtc = null)
    {
        // A past target end requires a start that precedes it: the domain
        // validates the schedule, so the fixture starts projects 30 days back.
        DateTimeOffset startDateUtc = targetEndDateUtc is { } end ? end.AddDays(-30) : DateTimeOffset.UtcNow;

        return Project.Create(
            $"Project {Guid.NewGuid():N}"[..20],
            $"PRJ-{Guid.NewGuid():N}"[..6],
            Guid.NewGuid(),
            managerId ?? Guid.NewGuid(),
            status: status,
            startDateUtc: startDateUtc,
            targetEndDateUtc: targetEndDateUtc);
    }

    private static TaskItem CreateTask(
        Project project,
        Guid? assignee = null,
        DateTimeOffset? dueDateUtc = null,
        TaskItemStatus status = TaskItemStatus.Todo) =>
        TaskItem.Rehydrate(
            default,
            Guid.NewGuid(),
            $"Task {Guid.NewGuid():N}"[..20],
            null,
            project.PublicId,
            assignee,
            TaskPriority.Medium,
            status,
            dueDateUtc,
            status == TaskItemStatus.Completed ? DateTimeOffset.UtcNow : null);

    private static GetNotificationsQueryHandler CreateHandler(
        FakeTaskRepository tasks,
        FakeProjectRepository projects) =>
        new(tasks, projects);

    [Fact]
    public async Task Handle_ReportsOverdueAndDueSoonTasks()
    {
        var project = CreateProject();
        TaskItem overdue = CreateTask(project, EmployeeId, DateTimeOffset.UtcNow.AddHours(-5));
        TaskItem dueSoon = CreateTask(project, EmployeeId, DateTimeOffset.UtcNow.AddHours(2));
        TaskItem later = CreateTask(project, EmployeeId, DateTimeOffset.UtcNow.AddDays(7));
        var tasks = new FakeTaskRepository([overdue, dueSoon, later]);
        var handler = CreateHandler(tasks, new FakeProjectRepository([project]));

        var response = await handler.Handle(
            new GetNotificationsQuery(AdminCaller),
            CancellationToken.None);

        Assert.Equal(2, response.Count);
        Assert.Equal(response.Notifications[0].EntityPublicId, overdue.PublicId);
        Assert.Equal("high", response.Notifications[0].Severity);
        Assert.Equal("overdue-task", response.Notifications[0].Type);
        Assert.Equal(response.Notifications[1].EntityPublicId, dueSoon.PublicId);
        Assert.Equal("medium", response.Notifications[1].Severity);
        Assert.Equal("due-soon-task", response.Notifications[1].Type);
        // Overdue sorts before due-soon; a task appears once at most.
        Assert.DoesNotContain(response.Notifications, item => item.EntityPublicId == later.PublicId);
    }

    [Fact]
    public async Task Handle_ExcludesCompletedTasks()
    {
        var project = CreateProject();
        TaskItem completed = CreateTask(project, EmployeeId, DateTimeOffset.UtcNow.AddHours(-5), TaskItemStatus.Completed);
        TaskItem upcoming = CreateTask(project, EmployeeId, DateTimeOffset.UtcNow.AddHours(2), TaskItemStatus.Completed);
        var tasks = new FakeTaskRepository([completed, upcoming]);
        var handler = CreateHandler(tasks, new FakeProjectRepository([project]));

        var response = await handler.Handle(
            new GetNotificationsQuery(AdminCaller),
            CancellationToken.None);

        Assert.Empty(response.Notifications);
        Assert.Equal(0, response.Count);
    }

    [Fact]
    public async Task Handle_ManagerSeesOnlyLedProjects()
    {
        var led = CreateProject(ManagerId);
        var foreign = CreateProject(OtherManagerId);
        var tasks = new FakeTaskRepository([
            CreateTask(led, Guid.NewGuid(), DateTimeOffset.UtcNow.AddHours(-5)),
            CreateTask(foreign, Guid.NewGuid(), DateTimeOffset.UtcNow.AddHours(-5)),
        ]);
        var projects = new FakeProjectRepository([led, foreign]);
        var handler = CreateHandler(tasks, projects);

        var response = await handler.Handle(
            new GetNotificationsQuery(ManagerCaller),
            CancellationToken.None);

        Assert.Equal(1, response.Count);
        Assert.Equal("overdue-task", response.Notifications[0].Type);
    }

    [Fact]
    public async Task Handle_EmployeeSeesOnlyOwnTasks()
    {
        var project = CreateProject();
        var tasks = new FakeTaskRepository([
            CreateTask(project, EmployeeId, DateTimeOffset.UtcNow.AddHours(-5)),
            CreateTask(project, Guid.NewGuid(), DateTimeOffset.UtcNow.AddHours(-5)),
            CreateTask(project, EmployeeId, DateTimeOffset.UtcNow.AddHours(1)),
        ]);
        var projects = new FakeProjectRepository([project]);
        var handler = CreateHandler(tasks, projects);

        var response = await handler.Handle(
            new GetNotificationsQuery(EmployeeCaller),
            CancellationToken.None);

        // Overdue own task + due-soon own task; nobody else's tasks leak in.
        Assert.Equal(2, response.Count);
        Assert.All(response.Notifications, item => Assert.Equal("task", item.EntityType));
    }

    [Fact]
    public async Task Handle_EmployeeReceivesNoProjectNotifications()
    {
        var lateButInvisibleProject = CreateProject(
            status: ProjectStatus.Active,
            targetEndDateUtc: DateTimeOffset.UtcNow.AddDays(-1));
        var tasks = new FakeTaskRepository();
        var projects = new FakeProjectRepository([lateButInvisibleProject]);
        var handler = CreateHandler(tasks, projects);

        var response = await handler.Handle(
            new GetNotificationsQuery(EmployeeCaller),
            CancellationToken.None);

        Assert.DoesNotContain(response.Notifications, item => item.EntityType == "project");
    }

    [Fact]
    public async Task Handle_ManagerSeesLateOwnProjectsOnly()
    {
        var lateLed = CreateProject(
            ManagerId,
            ProjectStatus.Active,
            DateTimeOffset.UtcNow.AddDays(-2));
        var onTrack = CreateProject(ManagerId);
        var lateForeign = CreateProject(
            OtherManagerId,
            ProjectStatus.Active,
            DateTimeOffset.UtcNow.AddDays(-3));
        var projects = new FakeProjectRepository([lateLed, onTrack, lateForeign]);
        var handler = CreateHandler(new FakeTaskRepository(), projects);

        var response = await handler.Handle(
            new GetNotificationsQuery(ManagerCaller),
            CancellationToken.None);

        var projectNotification = Assert.Single(
            response.Notifications,
            item => item.EntityType == "project");
        Assert.Equal(lateLed.PublicId, projectNotification.EntityPublicId);
        Assert.Equal("low", projectNotification.Severity);
    }

    [Fact]
    public async Task Handle_CompletedProjectsProduceNoLateNotification()
    {
        var led = CreateProject(
            ManagerId,
            ProjectStatus.Active,
            DateTimeOffset.UtcNow.AddDays(-2));
        led.ChangeStatus(ProjectStatus.Completed);
        var projects = new FakeProjectRepository([led]);
        var handler = CreateHandler(new FakeTaskRepository(), projects);

        var response = await handler.Handle(
            new GetNotificationsQuery(ManagerCaller),
            CancellationToken.None);

        Assert.DoesNotContain(response.Notifications, item => item.EntityType == "project");
    }
}
