using EnterpriseTaskManagement.Application.Common.Exceptions;
using EnterpriseTaskManagement.Application.Common.Security;
using EnterpriseTaskManagement.Application.Features.Tasks.Queries.GetAllTasks;
using EnterpriseTaskManagement.Domain.Entities.Projects;
using EnterpriseTaskManagement.Domain.Entities.Tasks;
using EnterpriseTaskManagement.Domain.Entities.Users;

using EnterpriseTaskManagement.Tests.Support;

namespace EnterpriseTaskManagement.Tests.Application;

/// <summary>
/// Exercises the server-side directory filters on <see cref="GetAllTasksQuery"/>
/// and the caller scoping that stays in force underneath them: an Admin sees
/// everything, a Manager only tasks in projects they lead, an Employee only
/// tasks assigned to themselves. Search matches title and description and
/// combines with the status, priority, project and assignee filters; counts
/// always distinguish the filtered result set from the unfiltered total.
/// </summary>
public sealed class TaskDirectoryQueryTests
{
    private static readonly CallerContext AdminCaller =
        new(Guid.NewGuid(), UserRole.Admin);

    private static readonly Guid ManagerId = Guid.NewGuid();

    private static readonly CallerContext ManagerCaller =
        new(ManagerId, UserRole.Manager);

    private static readonly Guid OtherManagerId = Guid.NewGuid();

    private static readonly CallerContext OtherManagerCaller =
        new(OtherManagerId, UserRole.Manager);

    private static readonly Guid EmployeeId = Guid.NewGuid();

    private static readonly CallerContext EmployeeCaller =
        new(EmployeeId, UserRole.Employee);

    private static int _counter;

    private static Project CreateProject(Guid? managerId = null) =>
        Project.Create(
            $"Project {_counter}",
            $"TSK-{_counter++:D4}",
            Guid.NewGuid(),
            managerId ?? Guid.NewGuid());

    private static TaskItem CreateTask(
        Project project,
        string title,
        string? description = null,
        Guid? assignee = null,
        TaskItemStatus status = TaskItemStatus.Todo,
        TaskPriority priority = TaskPriority.Medium,
        DateTimeOffset? dueDateUtc = null) =>
        TaskItem.Rehydrate(
            default,
            Guid.NewGuid(),
            title,
            description,
            project.PublicId,
            assignee,
            priority,
            status,
            dueDateUtc,
            status == TaskItemStatus.Completed ? DateTimeOffset.UtcNow : null);

    private static GetAllTasksQueryHandler CreateHandler(
        FakeTaskRepository tasks,
        params Project[] projects)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        return new GetAllTasksQueryHandler(tasks, new FakeProjectRepository(projects));
    }

    [Fact]
    public async Task Handle_SearchMatchesTitleAndDescription()
    {
        Project project = CreateProject();
        TaskItem titled = CreateTask(project, "Write the runbook");
        TaskItem described = CreateTask(project, "Server setup", "Update the runbook for deployments");
        TaskItem untitled = CreateTask(project, "Paint the fences");
        var tasks = new FakeTaskRepository([titled, described, untitled]);
        var handler = CreateHandler(tasks, project);

        var byTitle = await handler.Handle(
            new GetAllTasksQuery(Search: "fences", Caller: AdminCaller),
            CancellationToken.None);
        // The description hit is included: "runbook" appears in a title and,
        // separately, in another task's description.
        var bothTexts = await handler.Handle(
            new GetAllTasksQuery(Search: "runbook", Caller: AdminCaller),
            CancellationToken.None);
        var byDescription = await handler.Handle(
            new GetAllTasksQuery(Search: "deployments", Caller: AdminCaller),
            CancellationToken.None);

        Assert.Equal(untitled.PublicId, Assert.Single(byTitle.Tasks).PublicId);
        Assert.Equal(2, bothTexts.Tasks.Count);
        Assert.Equal(described.PublicId, Assert.Single(byDescription.Tasks).PublicId);
    }

    [Fact]
    public async Task Handle_FiltersByStatusAndCombinesWithSearch()
    {
        Project project = CreateProject();
        TaskItem open = CreateTask(project, "Alpha", status: TaskItemStatus.InProgress);
        TaskItem blocked = CreateTask(project, "Beta", status: TaskItemStatus.Blocked);
        var tasks = new FakeTaskRepository([open, blocked]);
        var handler = CreateHandler(tasks, project);

        var inProgressOnly = await handler.Handle(
            new GetAllTasksQuery(Status: TaskItemStatus.InProgress, Caller: AdminCaller),
            CancellationToken.None);
        var combined = await handler.Handle(
            new GetAllTasksQuery(Search: "alpha", Status: TaskItemStatus.InProgress, Caller: AdminCaller),
            CancellationToken.None);
        var conflicting = await handler.Handle(
            new GetAllTasksQuery(Search: "alpha", Status: TaskItemStatus.Blocked, Caller: AdminCaller),
            CancellationToken.None);

        Assert.Equal(open.PublicId, Assert.Single(inProgressOnly.Tasks).PublicId);
        Assert.Equal(open.PublicId, Assert.Single(combined.Tasks).PublicId);
        Assert.Empty(conflicting.Tasks);
    }

    [Fact]
    public async Task Handle_FiltersByPriorityAndCombinesWithStatus()
    {
        Project project = CreateProject();
        TaskItem critical = CreateTask(project, "Alpha", priority: TaskPriority.Critical);
        TaskItem low = CreateTask(project, "Beta", priority: TaskPriority.Low);
        var tasks = new FakeTaskRepository([critical, low]);
        var handler = CreateHandler(tasks, project);

        var criticalOnly = await handler.Handle(
            new GetAllTasksQuery(Priority: TaskPriority.Critical, Caller: AdminCaller),
            CancellationToken.None);
        var todoAndLow = await handler.Handle(
            new GetAllTasksQuery(
                Status: TaskItemStatus.Todo,
                Priority: TaskPriority.Low,
                Caller: AdminCaller),
            CancellationToken.None);

        Assert.Equal(critical.PublicId, Assert.Single(criticalOnly.Tasks).PublicId);
        Assert.Equal(low.PublicId, Assert.Single(todoAndLow.Tasks).PublicId);
    }

    [Fact]
    public async Task Handle_FiltersByProjectAndAssignee()
    {
        Guid assignee = Guid.NewGuid();
        Project project = CreateProject();
        Project otherProject = CreateProject();
        TaskItem mine = CreateTask(project, "Alpha", assignee: assignee);
        TaskItem elsewhere = CreateTask(otherProject, "Beta");
        var tasks = new FakeTaskRepository([mine, elsewhere]);
        var handler = CreateHandler(tasks, project, otherProject);

        var byProject = await handler.Handle(
            new GetAllTasksQuery(ProjectId: project.PublicId, Caller: AdminCaller),
            CancellationToken.None);
        var byAssignee = await handler.Handle(
            new GetAllTasksQuery(AssignedUserId: assignee, Caller: AdminCaller),
            CancellationToken.None);

        Assert.Equal(mine.PublicId, Assert.Single(byProject.Tasks).PublicId);
        Assert.Equal(mine.PublicId, Assert.Single(byAssignee.Tasks).PublicId);
    }

    [Fact]
    public async Task Handle_ReportsFilteredCountAndUnfilteredTotal()
    {
        Project project = CreateProject();
        TaskItem open = CreateTask(project, "Alpha", status: TaskItemStatus.InProgress);
        TaskItem blocked = CreateTask(project, "Beta", status: TaskItemStatus.Blocked);
        var tasks = new FakeTaskRepository([open, blocked]);
        var handler = CreateHandler(tasks, project);

        var response = await handler.Handle(
            new GetAllTasksQuery(Status: TaskItemStatus.InProgress, Caller: AdminCaller),
            CancellationToken.None);

        Assert.Equal(2, response.TotalCount);
        Assert.Equal(1, response.Count);
        Assert.Equal(open.PublicId, Assert.Single(response.Tasks).PublicId);
    }

    [Fact]
    public async Task Handle_ExcludesSoftDeletedTasksFromResultsAndTotals()
    {
        Project project = CreateProject();
        TaskItem kept = CreateTask(project, "Alpha");
        TaskItem deleted = CreateTask(project, "Beta");
        deleted.Delete("admin@example.com");
        var tasks = new FakeTaskRepository([kept, deleted]);
        var handler = CreateHandler(tasks, project);

        var response = await handler.Handle(
            new GetAllTasksQuery(Caller: AdminCaller),
            CancellationToken.None);

        Assert.Equal(1, response.TotalCount);
        Assert.Equal(1, response.Count);
        Assert.Equal(kept.PublicId, Assert.Single(response.Tasks).PublicId);
    }

    [Fact]
    public async Task Handle_AdminCallerSeesEverything()
    {
        Project led = CreateProject(ManagerId);
        Project foreign = CreateProject(OtherManagerId);
        var tasks = new FakeTaskRepository([
            CreateTask(led, "A"),
            CreateTask(foreign, "B"),
            CreateTask(foreign, "C"),
        ]);
        var handler = CreateHandler(tasks, led, foreign);

        var response = await handler.Handle(
            new GetAllTasksQuery(Caller: AdminCaller),
            CancellationToken.None);

        Assert.Equal(3, response.Count);
        Assert.Equal(3, response.TotalCount);
    }

    [Fact]
    public async Task Handle_ManagerCallerSeesOnlyLedProjects()
    {
        Project led = CreateProject(ManagerId);
        Project foreign = CreateProject(OtherManagerId);
        var tasks = new FakeTaskRepository([
            CreateTask(led, "Alpha"),
            CreateTask(foreign, "Beta"),
        ]);
        var handler = CreateHandler(tasks, led, foreign);

        var response = await handler.Handle(
            new GetAllTasksQuery(Caller: ManagerCaller),
            CancellationToken.None);

        Assert.Equal(1, response.Count);
        Assert.Equal("Alpha", response.Tasks[0].Title);
        // The unfiltered total is a directory figure, never a leak of scope.
        Assert.Equal(2, response.TotalCount);
    }

    [Fact]
    public async Task Handle_EmployeeCallerSeesOnlyOwnTasks()
    {
        Project project = CreateProject();
        var tasks = new FakeTaskRepository([
            CreateTask(project, "Mine", assignee: EmployeeId),
            CreateTask(project, "Theirs", assignee: Guid.NewGuid()),
            CreateTask(project, "Unassigned"),
        ]);
        var handler = CreateHandler(tasks, project);

        var response = await handler.Handle(
            new GetAllTasksQuery(Caller: EmployeeCaller),
            CancellationToken.None);

        Assert.Equal(1, response.Count);
        Assert.Equal("Mine", response.Tasks[0].Title);
        Assert.Equal(3, response.TotalCount);
    }

    [Fact]
    public async Task Handle_ManagerProjectFilterOutsideScopeIsRejected()
    {
        Project foreign = CreateProject(OtherManagerId);
        var tasks = new FakeTaskRepository([CreateTask(foreign, "Beta")]);
        var handler = CreateHandler(tasks, foreign);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            new GetAllTasksQuery(ProjectId: foreign.PublicId, Caller: ManagerCaller),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_EmployeeAssigneeFilterForSomebodyElseIsRejected()
    {
        Project project = CreateProject();
        var tasks = new FakeTaskRepository([CreateTask(project, "Theirs", assignee: Guid.NewGuid())]);
        var handler = CreateHandler(tasks, project);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            new GetAllTasksQuery(AssignedUserId: Guid.NewGuid(), Caller: EmployeeCaller),
            CancellationToken.None));
    }
}
